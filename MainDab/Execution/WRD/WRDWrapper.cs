using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading;

namespace MainDabRedo.Execution.WRD
{
    // The WeAreDevs API is a native DLL that has to be driven from a single, non-UI thread.
    // This used to be a separate process talking over a named pipe; now it is just a worker thread.
    internal static class WRDWrapper
    {
        private static readonly BlockingCollection<Action> Queue = new BlockingCollection<Action>();
        private static readonly object StartLock = new object();
        private static Thread Worker;
        private static volatile bool Started;

        public static bool IsStarted => Started;

        private static void EnsureWorker()
        {
            lock (StartLock)
            {
                if (Worker != null) { return; }

                Worker = new Thread(WorkerLoop) { IsBackground = true, Name = "WRD API" };
                Worker.Start();
            }
        }

        private static void WorkerLoop()
        {
            foreach (var job in Queue.GetConsumingEnumerable())
            {
                try { job(); }
                catch (Exception ex) { Console.WriteLine($"WRD API worker error: {ex}"); }
            }
        }

        private static void Run(Action action)
        {
            EnsureWorker();

            using (var done = new ManualResetEventSlim())
            {
                Exception error = null;

                Queue.Add(() =>
                {
                    try { action(); }
                    catch (Exception ex) { error = ex; }
                    finally { done.Set(); }
                });

                done.Wait();

                if (error != null) { throw new Exception(error.Message, error); }
            }
        }

        private static T Run<T>(Func<T> func)
        {
            T result = default;
            Run(() => { result = func(); });
            return result;
        }

        // returns null on success, otherwise the reason it failed
        public static string Inject()
        {
            return Run(() =>
            {
                if (!WRDCert.EnsureBypassConfigurationEstablished())
                {
                    Console.WriteLine("Failed to create/install a locally signed certificate for mboost.me (required to bypass key system)");
                    WRDCert.CleanupBypassConfiguration();
                    return "Failed to create/install a locally signed certificate for mboost.me (required to bypass key system)";
                }

                if (!WRDCert.StartBypassServer())
                {
                    Console.WriteLine("Failed to start up the WRD API key system bypass local server");
                    WRDCert.CleanupBypassConfiguration();
                    return "Failed to start up the WRD API key system bypass local server";
                }

                try
                {
                    WRDAPI.Initialize();
                }
                finally
                {
                    // the request is over, so the certificate and hosts entry are no longer needed
                    WRDCert.CleanupBypassConfiguration();
                }

                Started = true;
                return null;
            });
        }

        public static void Execute(string script)
        {
            Run(() => WRDAPI.Execute(script));
        }

        public static bool IsInjected()
        {
            return Run(() => WRDAPI.IsInjected());
        }

        public static void Stop()
        {
            Started = false;
            BypassServer.Stop();
            WRDCert.CleanupBypassConfiguration();
        }
    }
}
