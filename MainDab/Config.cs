using System;
using System.IO;
using Newtonsoft.Json;

namespace MainDabRedo
{
    // User settings, persisted as Config.json next to the executable
    internal class Config
    {
        private const string FileName = "Config.json";
        private static readonly object Sync = new object();
        private static Config current;

        public static Config Current
        {
            get
            {
                lock (Sync)
                {
                    return current ?? (current = Load());
                }
            }
        }

        private static string FilePath => Paths.Resolve(FileName);

        public string DLL { get; set; }
        public bool TopMost { get; set; }
        public bool DiscordRPC { get; set; } = true;
        public bool IsDefaultTheme { get; set; } = true;
        public ThemeSettings Theme { get; set; } = new ThemeSettings();
        public string BypassCertificate { get; set; }

        private static Config Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var loaded = JsonConvert.DeserializeObject<Config>(File.ReadAllText(FilePath));
                    if (loaded != null)
                    {
                        loaded.Theme ??= new ThemeSettings();
                        return loaded;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Could not read {FileName}: {ex.Message}");
            }

            return new Config();
        }

        public void Save()
        {
            lock (Sync)
            {
                try
                {
                    File.WriteAllText(FilePath, JsonConvert.SerializeObject(this, Formatting.Indented));
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Could not write {FileName}: {ex.Message}");
                }
            }
        }
    }

    // Also the on-disk format of theme files, so the property names must stay as they are
    internal class ThemeSettings
    {
        public string MadeBy { get; set; }
        public string TopLeftBorderColour { get; set; }
        public string BottomRightBorderColour { get; set; }
        public string BackgroundImageURL { get; set; }
        public string BackgroundImageTransparency { get; set; }
    }
}
