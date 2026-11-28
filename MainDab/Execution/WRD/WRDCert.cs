using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;

namespace MainDabRedo.Execution.WRD
{
    public class WRDCert
    {
        // stupid key system bypass cert
        private const string Domain = "mboost.me";
        private const string Api = "api.mboost.me";
        private const string Localhost = "127.0.0.1";
        private const string CertSubject = "CN=mboost.me, OU=MainDab Development, O=mboost.me bypass, L=Central, S=VC, C=RV";
        private const string ServerAuthOid = "1.3.6.1.5.5.7.3.1";
        private const string HostsFilePath = @"C:\Windows\System32\drivers\etc\hosts";
        private const string HostsFileEntryTemplate = "{0} {1}";

        private const string HostsFileMarker = "# Local Bypass";
        private static X509Certificate2 ServerCertificate;
        private static bool ConfigurationEstablished;

        public static bool EnsureBypassConfigurationEstablished()
        {
            if (!IsAdministrator())
            {
                Console.WriteLine("MainDab is not running as administrator, cannot set up the key system bypass");
                return false;
            }

            if (ServerCertificate == null)
            {
                ServerCertificate = EnsureCertificate();
                if (ServerCertificate == null) { return false; }
            }
            else if (!IsCertificateInstalled(ServerCertificate) && !InstallCertificate(ServerCertificate))
            {
                return false;
            }

            ConfigurationEstablished = true;
            return ModifyHostsFile();
        }

        public static void CleanupBypassConfiguration()
        {
            if (!ConfigurationEstablished) { return; }
            ConfigurationEstablished = false;

            RemoveInstalledCertificate();
            RevertHostsFile();
        }

        public static bool StartBypassServer()
        {
            if (ServerCertificate == null) { return false; }
            return BypassServer.Start(ServerCertificate);
        }

        private static bool IsAdministrator()
        {
            using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
            var principal = new System.Security.Principal.WindowsPrincipal(identity);
            return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }

        private static X509Certificate2 EnsureCertificate()
        {
            X509Certificate2 cert = LoadCachedCertificate();

            if (cert == null)
            {
                Console.WriteLine("Certificate not found so generating and installing...");

                RemoveCertificatesBySubject();

                byte[] pfx = GenerateCertificatePfx();
                if (pfx == null) { return null; }

                cert = new X509Certificate2(pfx);
                SaveCachedCertificate(pfx);
            }

            if (!IsCertificateInstalled(cert) && !InstallCertificate(cert)) { return null; }

            return cert;
        }

        private static X509Certificate2 LoadCachedCertificate()
        {
            try
            {
                string pfx = Config.Current.BypassCertificate;
                if (!string.IsNullOrEmpty(pfx))
                {
                    return new X509Certificate2(Convert.FromBase64String(pfx));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Could not load the cached certificate: {ex.Message}");
            }

            return null;
        }

        private static void SaveCachedCertificate(byte[] pfx)
        {
            try
            {
                Config.Current.BypassCertificate = Convert.ToBase64String(pfx);
                Config.Current.Save();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Could not cache the certificate: {ex.Message}");
            }
        }

        private static byte[] GenerateCertificatePfx()
        {
            try
            {
                Console.WriteLine("Generating private key...");
                using var rsa = new RSACng(2048);

                var request = new CertificateRequest(
                    new X500DistinguishedName(CertSubject),
                    rsa,
                    HashAlgorithmName.SHA256,
                    RSASignaturePadding.Pkcs1);

                request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
                request.CertificateExtensions.Add(new X509KeyUsageExtension(
                    X509KeyUsageFlags.NonRepudiation | X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment,
                    false));
                request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
                    new OidCollection { new Oid(ServerAuthOid) },
                    false));

                var altNames = new SubjectAlternativeNameBuilder();
                altNames.AddDnsName(Domain);
                altNames.AddDnsName(Api);
                altNames.AddIpAddress(IPAddress.Parse(Localhost));
                request.CertificateExtensions.Add(altNames.Build());

                Console.WriteLine("Generating self-signed certificate for 10 years (more than enough)...");
                using var cert = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(10));

                return cert.Export(X509ContentType.Pfx);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error during certificate make: {ex.Message}");
                return null;
            }
        }

        private static bool IsCertificateInstalled(X509Certificate2 cert)
        {
            try
            {
                using var store = new X509Store(StoreName.Root, StoreLocation.LocalMachine);
                store.Open(OpenFlags.ReadOnly);
                return store.Certificates.Find(X509FindType.FindByThumbprint, cert.Thumbprint, false).Count > 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Could not check the certificate store: {ex.Message}");
                return false;
            }
        }

        private static bool InstallCertificate(X509Certificate2 cert)
        {
            try
            {
                Console.WriteLine("Installing certificate to Trusted Root Certification Authority...");
                using var store = new X509Store(StoreName.Root, StoreLocation.LocalMachine);
                store.Open(OpenFlags.ReadWrite);
                using var publicCert = new X509Certificate2(cert.RawData);
                store.Add(publicCert);
                Console.WriteLine("Certificate installed successfully.");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error installing certificate: {ex.Message}");
                return false;
            }
        }

        private static void RemoveCertificatesBySubject()
        {
            try
            {
                using var store = new X509Store(StoreName.Root, StoreLocation.LocalMachine);
                store.Open(OpenFlags.ReadWrite);

                foreach (var cert in store.Certificates)
                {
                    if (cert.Subject == CertSubject) { store.Remove(cert); }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Could not remove old certificates: {ex.Message}");
            }
        }

        private static bool ModifyHostsFile()
        {
            Console.WriteLine("Checking hosts file...");

            try
            {
                var lines = File.ReadAllLines(HostsFilePath).ToList();
                bool hostsFileChanged = false;

                // Check and add mboost.me entry
                string mboostEntry = string.Format(HostsFileEntryTemplate, Localhost, Domain);
                if (!IsHostsEntryPresent(lines, Domain))
                {
                    lines.Add(mboostEntry + " " + HostsFileMarker);
                    hostsFileChanged = true;
                    Console.WriteLine($"Added '{mboostEntry}' to hosts file.");
                }
                else
                {
                    Console.WriteLine($"Entry for '{Domain}' already present in hosts file.");
                }

                // Check and add api.mboost.me entry
                string apiMboostEntry = string.Format(HostsFileEntryTemplate, Localhost, Api);
                if (!IsHostsEntryPresent(lines, Api))
                {
                    lines.Add(apiMboostEntry + " " + HostsFileMarker);
                    hostsFileChanged = true;
                    Console.WriteLine($"Added '{apiMboostEntry}' to hosts file.");
                }
                else
                {
                    Console.WriteLine($"Entry for '{Api}' already present in hosts file.");
                }

                if (hostsFileChanged)
                {
                    File.WriteAllLines(HostsFilePath, lines);
                    Console.WriteLine("Hosts file updated. Flushing DNS cache...");
                    FlushDnsCache();
                    Console.WriteLine("DNS cache flushed.");
                }
                else
                {
                    Console.WriteLine("No changes needed for hosts file.");
                }

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error modifying hosts file: {ex.Message}");
                return false;
            }
        }

        private static bool IsHostsEntryPresent(List<string> lines, string domain)
        {
            var pattern = new Regex($@"^(?:\d{{1,3}}\.\d{{1,3}}\.\d{{1,3}}\.\d{{1,3}}\s+)?(?i:{domain})(\s+#.*)?$", RegexOptions.Multiline);
            return lines.Any(line => pattern.IsMatch(line.Trim()));
        }

        private static void RemoveInstalledCertificate()
        {
            if (ServerCertificate == null) { return; }

            try
            {
                using var store = new X509Store(StoreName.Root, StoreLocation.LocalMachine);
                store.Open(OpenFlags.ReadWrite);

                var matches = store.Certificates.Find(X509FindType.FindByThumbprint, ServerCertificate.Thumbprint, false);
                foreach (var cert in matches)
                {
                    store.Remove(cert);
                    Console.WriteLine("Removed the bypass certificate from the certificate store.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Could not remove the bypass certificate: {ex.Message}");
            }
        }

        private static void RevertHostsFile()
        {
            try
            {
                var lines = File.ReadAllLines(HostsFilePath).ToList();
                int removed = lines.RemoveAll(IsBypassHostsEntry);
                if (removed == 0) { return; }

                File.WriteAllLines(HostsFilePath, lines);
                Console.WriteLine($"Removed {removed} bypass entry/entries from the hosts file. Flushing DNS cache...");
                FlushDnsCache();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Could not revert the hosts file: {ex.Message}");
            }
        }

        private static bool IsBypassHostsEntry(string line)
        {
            string trimmed = line.Trim();
            return trimmed.EndsWith(HostsFileMarker, StringComparison.OrdinalIgnoreCase)
                && trimmed.IndexOf(Domain, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void FlushDnsCache()
        {
            // ipconfig /flushdns command
            var psi = new ProcessStartInfo("ipconfig", "/flushdns")
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using var process = Process.Start(psi);
            process.WaitForExit();
        }
    }
}
