using System;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;

namespace MainDabRedo.Execution.WRD
{
    // In-process replacement for the Node.js WRDFakeServer: answers every request with {"success":true}
    // over TLS on 127.0.0.1:443 so the WeAreDevs API key check passes.
    internal static class BypassServer
    {
        // basic config
        private const int Port = 443;
        private const int MaxHeaderBytes = 16 * 1024;
        private const int MaxBodyBytes = 1024 * 1024;
        private const int BindAttempts = 10;
        private const int BindRetryDelayMs = 300;

        private static readonly byte[] ResponseBody = Encoding.UTF8.GetBytes("{\"success\":true}");
        private static readonly object Sync = new object();

        private static TcpListener Listener;
        private static Thread AcceptThread;
        private static X509Certificate2 Certificate;

        public static bool Start(X509Certificate2 certificate)
        {
            lock (Sync)
            {
                if (Listener != null) { return true; }

                Certificate = certificate;

                for (int attempt = 1; attempt <= BindAttempts; attempt++)
                {
                    try
                    {
                        var listener = new TcpListener(IPAddress.Loopback, Port);
                        listener.Start();
                        Listener = listener;
                        break;
                    }
                    catch (SocketException ex)
                    {
                        if (attempt == BindAttempts)
                        {
                            Console.WriteLine($"Failed to listen on 127.0.0.1:{Port}: {ex.Message}");
                            return false;
                        }

                        // a previous bypass server may still be releasing the port
                        Thread.Sleep(BindRetryDelayMs);
                    }
                }

                AcceptThread = new Thread(AcceptLoop) { IsBackground = true, Name = "WRD bypass server" };
                AcceptThread.Start();

                Console.WriteLine($"Bypass server listening on https://127.0.0.1:{Port}");
                return true;
            }
        }

        public static void Stop()
        {
            lock (Sync)
            {
                if (Listener == null) { return; }

                try { Listener.Stop(); } catch { }
                Listener = null;
                AcceptThread = null;
                Console.WriteLine("Bypass server stopped");
            }
        }

        private static void AcceptLoop()
        {
            while (true)
            {
                TcpListener listener;
                lock (Sync) { listener = Listener; }
                if (listener == null) { return; }

                TcpClient client;
                try
                {
                    client = listener.AcceptTcpClient();
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
                catch (SocketException)
                {
                    lock (Sync) { if (Listener == null) { return; } }
                    continue;
                }

                ThreadPool.QueueUserWorkItem(_ => HandleClient(client));
            }
        }

        private static void HandleClient(TcpClient client)
        {
            using (client)
            {
                try
                {
                    client.ReceiveTimeout = 10000;
                    client.SendTimeout = 10000;

                    using var ssl = new SslStream(client.GetStream(), false);
                    ssl.AuthenticateAsServer(Certificate, false, SslProtocols.Tls12 | SslProtocols.Tls11, false);

                    string headers = ReadRequestHeaders(ssl, out int bodyAlreadyRead);
                    Console.WriteLine($"Bypass request: {FirstLine(headers)}");

                    // drain any request body so the client is not still uploading when we close
                    int contentLength = ParseContentLength(headers);
                    int bodyRemaining = contentLength - bodyAlreadyRead;
                    if (bodyRemaining > 0) { Drain(ssl, bodyRemaining); }

                    var head = new StringBuilder();
                    head.Append("HTTP/1.1 200 OK\r\n");
                    head.Append("Content-Type: application/json\r\n");
                    head.Append("Content-Length: ").Append(ResponseBody.Length).Append("\r\n");
                    head.Append("Connection: close\r\n\r\n");

                    byte[] headBytes = Encoding.ASCII.GetBytes(head.ToString());
                    ssl.Write(headBytes, 0, headBytes.Length);
                    ssl.Write(ResponseBody, 0, ResponseBody.Length);
                    ssl.Flush();

                    try { ssl.ShutdownAsync().Wait(1000); } catch { }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Bypass request failed: {ex.Message}");
                }
            }
        }

        private static string ReadRequestHeaders(Stream stream, out int bodyAlreadyRead)
        {
            var buffer = new byte[MaxHeaderBytes];
            int total = 0;

            while (total < buffer.Length)
            {
                int read = stream.Read(buffer, total, buffer.Length - total);
                if (read <= 0) { break; }
                total += read;

                int headerEnd = IndexOfHeaderTerminator(buffer, total);
                if (headerEnd >= 0)
                {
                    bodyAlreadyRead = total - headerEnd;
                    return Encoding.ASCII.GetString(buffer, 0, headerEnd);
                }
            }

            bodyAlreadyRead = 0;
            return Encoding.ASCII.GetString(buffer, 0, total);
        }

        // returns the index just past the CRLFCRLF that ends the header block, or -1
        private static int IndexOfHeaderTerminator(byte[] buffer, int length)
        {
            for (int i = 3; i < length; i++)
            {
                if (buffer[i - 3] == (byte)'\r' && buffer[i - 2] == (byte)'\n' && buffer[i - 1] == (byte)'\r' && buffer[i] == (byte)'\n')
                {
                    return i + 1;
                }
            }
            return -1;
        }

        private static string FirstLine(string headers)
        {
            int lineEnd = headers.IndexOf("\r\n", StringComparison.Ordinal);
            return lineEnd < 0 ? headers : headers.Substring(0, lineEnd);
        }

        private static int ParseContentLength(string headers)
        {
            foreach (string line in headers.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries))
            {
                int colon = line.IndexOf(':');
                if (colon < 0) { continue; }
                if (!line.Substring(0, colon).Trim().Equals("Content-Length", StringComparison.OrdinalIgnoreCase)) { continue; }

                if (int.TryParse(line.Substring(colon + 1).Trim(), out int length))
                {
                    return Math.Min(length, MaxBodyBytes);
                }
            }
            return 0;
        }

        private static void Drain(Stream stream, int length)
        {
            var buffer = new byte[Math.Min(length, 8192)];
            int remaining = length;
            while (remaining > 0)
            {
                int read = stream.Read(buffer, 0, Math.Min(buffer.Length, remaining));
                if (read <= 0) { return; }
                remaining -= read;
            }
        }
    }
}
