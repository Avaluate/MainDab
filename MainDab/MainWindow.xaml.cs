/*
     __  __       _       _____        _     
    |  \/  |     (_)     |  __ \      | |    
    | \  / | __ _ _ _ __ | |  | | __ _| |__  
    | |\/| |/ _` | | '_ \| |  | |/ _` | '_ \ 
    | |  | | (_| | | | | | |__| | (_| | |_) |
    |_|  |_|\__,_|_|_| |_|_____/ \__,_|_.__/ 
                 
    MainDab is a Roblox exploit frontend containing a key system bypass. Made in 2020, still
    functioning in 2026.

    Discord: https://maindab.org/discord
    Telegram: https://t.me/maindabnow
    GitHub: https://github.com/Avaluate/MainDab

    WeAreDevs API obtained from https://wearedevs.net/d/Exploit%20API
*/

using DiscordRPC;
using DiscordRPC.Logging;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Highlighting;
using ICSharpCode.AvalonEdit.Highlighting.Xshd;
using MainDabRedo.Execution;
using MainDabRedo.Execution.WRD;
using Microsoft.Win32;
using Newtonsoft.Json;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Xml;

namespace MainDabRedo
{

    public partial class MainWindow : Window
    {
        // VARIABLES //
        string CurrentVersion = "MainDab 15.3 REL";
        string DefaultTextEditorText = "--[[\r\nWelcome to MainDab!\r\nMake sure to join MainDab's Discord at maindab.org/discord\r\nIf you need help, join our Discord!\r\n--]]\r\n-- Paste in your text below this comment.\r\n\r\nprint(\"MainDab Moment\")";
        bool InjectionInProgress = false;

        // Animation variables
        private bool CloseCompleted = false; // Window fade-in

        // Scripthub stuff
        bool IsScriptHubOpened = false;
        bool IsGameHubOpened = false;

        // Theme
        bool IsDefaultTheme = true;
        bool IsAvalonLoaded = false;
        string CurrentLuaXSHDLocation = "";

        string LeftRGB = ""; // Top left gradient
        string RightRGB = ""; // Bottom right gradient
        string BGImageURL = ""; // Background image URL
        string BGTransparency = ""; // Background image transparency, on a 0 to 1 scale


        // Editor colour
        static int AvalonEditBGA = 6; // A (Transparency)
        static int AvalonEditBGR = 47; // R
        static int AvalonEditBGG = 47; // G
        static int AvalonEditBGB = 49; // B
        string AvalonEditFont = "Consolas";

        bool IsInjected = false;
        Array scripts = null;
        Array gamescripts = null;
        WebClient WebStuff = new WebClient();


        [DllImport("kernel32.dll")]
        static extern IntPtr GetConsoleWindow();

        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr hWnd, int nCmdShow); // show = 5, hide = 0

        // WINDOW INITILISATION //
        public MainWindow()
        {
            Console.WriteLine($"  __  __       _       _____        _     \r\n |  \\/  |     (_)     |  __ \\      | |    \r\n | \\  / | __ _ _ _ __ | |  | | __ _| |__  \r\n | |\\/| |/ _` | | '_ \\| |  | |/ _` | '_ \\ \r\n | |  | | (_| | | | | | |__| | (_| | |_) |\r\n |_|  |_|\\__,_|_|_| |_|_____/ \\__,_|_.__/\n\n${CurrentVersion}, by Avaluate (Main_EX) | maindab.org/discord\n"); // i love maindab

            InitializeComponent();
            MainWin.WindowStartupLocation = WindowStartupLocation.CenterScreen; // Center MainDab to the middle of the screen
                                                                                // UPDATE SYSTEM //

            // First, we want to check and see if the updater is still there


            if (File.Exists(Paths.Resolve("MainDabDownloader.exe")))
            {
                Console.WriteLine("MainDab Downloader found, deleting");
                File.Delete(Paths.Resolve("MainDabDownloader.exe")); // If it is, we should delete it
            }

            Console.WriteLine("Checking to see if MainDab is up to date");
            string Version = WebStuff.DownloadString("https://raw.githubusercontent.com/Avaluate/MainDabWeb/master/UpdateStuff/Version");
            WebStuff.Dispose();
            string OnlineVersion = Version.Split(new[] { '\r', '\n' }).FirstOrDefault();

            if (CurrentVersion != OnlineVersion)
            {
                Console.WriteLine("MainDab not up to date, downloading new version");

                WebStuff.DownloadFile("https://github.com/Avaluate/MainDabWeb/raw/main/MainDabDownloader.exe", Paths.Resolve("MainDabDownloader.exe"));
                WebStuff.Dispose();

                Process.Start(new ProcessStartInfo(Paths.Resolve("MainDabDownloader.exe")) { WorkingDirectory = Paths.Base });
                Environment.Exit(0);
            }

            // SETUP //

            Console.WriteLine("Checking to see if directories exist");

            if (!Directory.Exists(Paths.Resolve("Applications"))) // Tools
            {
                Console.WriteLine("Created new directory: Applications");
                Directory.CreateDirectory(Paths.Resolve("Applications"));
            }
            if (!Directory.Exists(Paths.Resolve("EditorThemes")))
            {
                Console.WriteLine("Created new directory: EditorThemes");
                Directory.CreateDirectory(Paths.Resolve("EditorThemes"));
            }
            if (!Directory.Exists(Paths.Resolve("Scripts")))
            {
                Console.WriteLine("Created new directory: Scripts");
                Directory.CreateDirectory(Paths.Resolve("Scripts"));
            }
            if (!Directory.Exists(Paths.Resolve("Themes")))
            {
                Console.WriteLine("Created new directory: Themes");
                Directory.CreateDirectory(Paths.Resolve("Themes"));
            }
           
            if (!File.Exists(Paths.Resolve("wearedevs_exploit_api.dll")))
            {
                try
                {
                    Console.WriteLine("Downloading wearedevs_exploit_api.dll, please wait...");
                    WebStuff.DownloadFile("https://wrdcdn.net/r/2/exploit%20api/wearedevs_exploit_api.dll", Paths.Resolve("wearedevs_exploit_api.dll"));
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Failed to download original wearedevs_exploit_api.dll: " + ex + ", so now will try GitHub mirror");
                    try
                    {
                        WebStuff.DownloadFile("https://github.com/wcrddn/wcrddn.github.io/raw/main/wearedevs_exploit_api.dll", Paths.Resolve("wearedevs_exploit_api.dll"));
                    }
                    catch (Exception ex1)
                    {
                        Console.WriteLine("Failed to download wearedevs_exploit_api.dll even from mirror: " + ex1 + "\nMainDab DEPENDS on the existence of this file, so MainDab cannot be ran. Please contact MainDab staff for help...");
                    }
                }
            }

            // Theme checking for Avalon stuff, etc
            Console.WriteLine("Updating Avalon theme definitions (text editor syntax highlighting)");
            if (File.Exists(Paths.Resolve("EditorThemes\\lua_md_default.xshd")))
            {
                File.Delete(Paths.Resolve("EditorThemes\\lua_md_default.xshd"));
            }
            string penis = WebStuff.DownloadString("https://raw.githubusercontent.com/Avaluate/MainDabWeb/master/Themes/lua_md_default.xshd");
            File.WriteAllText(Paths.Resolve("EditorThemes\\lua_md_default.xshd"), penis);

            CurrentLuaXSHDLocation = Paths.Resolve("EditorThemes\\lua_md_default.xshd");
            IsAvalonLoaded = true;

            this.Dispatcher.Invoke(async () =>
            {
                Console.WriteLine("Loading script hub data...");
                scripts = await ScriptHub.MainDabSC.GetSCData();
                gamescripts = await ScriptHub.MainDabGSC.GetGSCData();
            });

            Console.Title = "MainDab";
            Console.WriteLine("All done!\n");
        }

        // Make MainDab actually draggable
        private void Rectangle_MouseDown(object sender, MouseButtonEventArgs e)
        {
            DragMove();
        }

        // Theme settings
        private void ThemeLoading(object sender, RoutedEventArgs e)
        {
            try
            {
                Config config = Config.Current;
                if (!config.IsDefaultTheme)
                {
                    string LeftRGBVal = config.Theme.TopLeftBorderColour;
                    string RightRGBVal = config.Theme.BottomRightBorderColour;
                    string BGImageURLVal = config.Theme.BackgroundImageURL;
                    float transparencyval = float.Parse(config.Theme.BackgroundImageTransparency);
                    transparencyval = transparencyval / 100;

                    // Border
                    var conv = new ColorConverter();
                    LinearGradientBrush brushy = new LinearGradientBrush();
                    brushy.StartPoint = new Point(0, 0);
                    brushy.EndPoint = new Point(1, 1);
                    brushy.GradientStops.Add(new GradientStop((Color)conv.ConvertFrom(LeftRGBVal), 0.0));
                    brushy.GradientStops.Add(new GradientStop((Color)conv.ConvertFrom(RightRGBVal), 0.0));
                    WindowBorder.BorderBrush = brushy;

                    ImageBrush bb = new ImageBrush();
                    Image image = new Image();
                    image.Source = new BitmapImage(new Uri(BGImageURLVal));
                    image.Opacity = transparencyval;
                    bb.ImageSource = image.Source;
                    bb.Opacity = transparencyval;
                    MainGrid.Background = bb;
                    MainGrid.Background.Opacity = transparencyval;

                    IsDefaultTheme = false;
                }
            }
            catch
            {
                // Prevent themes from breaking MainDab on startup
            }

        }


        // TAB CREATION FUNCTIONS //
        // Honestly these functions were actually pasted off other sources A LONG TIME AGO
        // http://avalonedit.net/documentation/ for any other references
        // Note that these are also "Sentinel" tabs

        public TextEditor CreateNewTab()
        {
            TextEditor textEditor = new TextEditor
            {
                // Setup some settings
                LineNumbersForeground = new SolidColorBrush(Color.FromRgb(199, 197, 197)),
                ShowLineNumbers = true,
                Foreground = new SolidColorBrush(Color.FromRgb(255, 255, 255)),
                Background = new SolidColorBrush(Color.FromArgb((byte)AvalonEditBGA, (byte)AvalonEditBGR, (byte)AvalonEditBGB, (byte)AvalonEditBGG)),
                FontFamily = new FontFamily(AvalonEditFont),
                HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
                VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
                WordWrap = true
            };

            textEditor.Options.EnableEmailHyperlinks = false;
            textEditor.Options.EnableHyperlinks = false;
            textEditor.Options.AllowScrollBelowDocument = false;

            while (IsAvalonLoaded == false) // oh dear
            {
                Thread.Sleep(100);
            }

            Stream xshd_stream = File.OpenRead(CurrentLuaXSHDLocation);
            XmlTextReader xshd_reader = new XmlTextReader(xshd_stream);
            textEditor.SyntaxHighlighting = HighlightingLoader.Load(xshd_reader, HighlightingManager.Instance); // Now finally set it

            xshd_reader.Close();
            xshd_stream.Close();
            return textEditor;
        }

        public TextEditor CurrentTabWithStuff()
        {
            return this.TabControl.SelectedContent as TextEditor;
        }

        public TabItem CreateTab(string text = "", string title = "Tab")
        {
            title = title + " " + TabControl.Items.Count.ToString();
            bool loaded = false;

            TextEditor textEditor = CreateNewTab();
            textEditor.Text = text;
            TabItem tab = new TabItem
            {
                Content = textEditor,
                Style = TryFindResource("Tab2") as Style,
                AllowDrop = true,
                Header = title

            };

            tab.Loaded += delegate (object source, RoutedEventArgs e)
            {
                if (loaded)
                {
                    return;
                }
                loaded = true;
            };

            // for "X" button
            tab.MouseDown += delegate (object sender, MouseButtonEventArgs farded)
            {
                if (farded.OriginalSource is Border)
                {
                    if (farded.MiddleButton == MouseButtonState.Pressed)
                    {
                        this.TabControl.Items.Remove(tab);
                        return;
                    }
                }
            };

            tab.Loaded += delegate (object seggs, RoutedEventArgs daddy)
            {
                tab.GetTemplateItem<System.Windows.Controls.Button>("CloseButton").Click += delegate (object sjdfaskdfasklf, RoutedEventArgs efdsn)
                {
                    this.TabControl.Items.Remove(tab);
                };

                loaded = true;
            };

            string oldHeader = title;
            this.TabControl.SelectedIndex = this.TabControl.Items.Add(tab);

            CurrentTabWithStuff().Text = DefaultTextEditorText;
            return tab;
        }

        private void TextEditorLoad(object sender, RoutedEventArgs e)
        {
            while (IsAvalonLoaded == false)
            {
                Thread.Sleep(100);
            }

            Stream input = File.OpenRead(CurrentLuaXSHDLocation);
            XmlTextReader xmlTextReader = new XmlTextReader(input);
            TextEditor.SyntaxHighlighting = HighlightingLoader.Load(xmlTextReader, HighlightingManager.Instance);

            Stream nya = File.OpenRead(CurrentLuaXSHDLocation);
            XmlTextReader xml = new XmlTextReader(nya);
            TextEditor.SyntaxHighlighting = HighlightingLoader.Load(xml, HighlightingManager.Instance);

            CurrentTabWithStuff().Text = DefaultTextEditorText;

            this.TabControl.GetTemplateItem<System.Windows.Controls.Button>("AddTabButton").Click += delegate (object s, RoutedEventArgs f)
            {
                this.CreateTab("", "Tab");
            };

            foreach (TabItem tab in TabControl.Items)
            {
                tab.GetTemplateItem<System.Windows.Controls.Button>("CloseButton").Width = 0;
            }
        }

        // This is similar to the function above, but it's actually for the texteditor that first spawns in
        private void TextEditor_Loaded(object sender, RoutedEventArgs e)
        {
            TextEditor.Options.EnableEmailHyperlinks = false;
            TextEditor.Options.EnableHyperlinks = false;
            TextEditor.Options.AllowScrollBelowDocument = false;

            MainWin.Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));

            while (IsAvalonLoaded == false)
            {
                Thread.Sleep(100);
            }

            Stream input = File.OpenRead(CurrentLuaXSHDLocation);
            XmlTextReader xmlTextReader = new XmlTextReader(input);
            CurrentTabWithStuff().SyntaxHighlighting = HighlightingLoader.Load(xmlTextReader, HighlightingManager.Instance);
        }

        // ADDITIONAL FUNCTIONS //
        public void DiscordRPC()
        {
            DiscordRpcClient client;
            client = new DiscordRpcClient("1385682532326183085")
            {
                Logger = new ConsoleLogger
                {
                    Level = LogLevel.Warning
                }
            };

            client.OnReady += delegate { };
            client.OnPresenceUpdate += delegate { };
            client.Initialize();
            client.SetPresence(new RichPresence()
            {
                Details = "Using " + CurrentVersion, // Status
                State = "Keyless Roblox Exploit (as in key system bypassed)",

                Timestamps = new Timestamps
                {
                    Start = DateTime.UtcNow,
                },

                Assets = new Assets
                {
                    LargeImageKey = "icon_maindab_v3",
                    LargeImageText = "MainDab Roblox Exploit",
                    SmallImageKey = "icon_maindab_v3_side"
                },

                Buttons = new DiscordRPC.Button[]
                {
                    new DiscordRPC.Button() { Label = "Join MainDab's Discord", Url = "https://maindab.org/discord" },
                    new DiscordRPC.Button() { Label = "Get MainDab (GitHub)", Url = "https://github.com/Avaluate/MainDab" }
                },

            });
        }

        // ANIMATIONS //
        private void HomePage_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Storyboard sb = TryFindResource("HomeOpen") as Storyboard;
            sb.Begin();

            // This is pretty damn stupid to do but oh well
            HomeGrid.Visibility = Visibility.Visible;
            ExecutorGrid.Visibility = Visibility.Hidden;
            ScriptHubGrid.Visibility = Visibility.Hidden;
            GameHubGrid.Visibility = Visibility.Hidden;
            ToolsGrid.Visibility = Visibility.Hidden;
            SettingsGrid.Visibility = Visibility.Hidden;
        }

        private void ExecutorPage_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Storyboard sb = TryFindResource("ExecutionOpen") as Storyboard;
            sb.Begin();

            HomeGrid.Visibility = Visibility.Hidden;
            ExecutorGrid.Visibility = Visibility.Visible;
            ScriptHubGrid.Visibility = Visibility.Hidden;
            GameHubGrid.Visibility = Visibility.Hidden;
            ToolsGrid.Visibility = Visibility.Hidden;
            SettingsGrid.Visibility = Visibility.Hidden;
        }
        private void ScriptHubPage_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Storyboard sb = TryFindResource("ScriptHubOpen") as Storyboard;
            sb.Begin();

            HomeGrid.Visibility = Visibility.Hidden;
            ExecutorGrid.Visibility = Visibility.Hidden;
            ScriptHubGrid.Visibility = Visibility.Visible;
            GameHubGrid.Visibility = Visibility.Hidden;
            ToolsGrid.Visibility = Visibility.Hidden;
            SettingsGrid.Visibility = Visibility.Hidden;

        }
        private void UtilitiesPage_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Storyboard sb = TryFindResource("ToolsOpen") as Storyboard;
            sb.Begin();

            HomeGrid.Visibility = Visibility.Hidden;
            ExecutorGrid.Visibility = Visibility.Hidden;
            ScriptHubGrid.Visibility = Visibility.Hidden;
            GameHubGrid.Visibility = Visibility.Hidden;
            ToolsGrid.Visibility = Visibility.Visible;
            SettingsGrid.Visibility = Visibility.Hidden;
        }
        private void SettingsPage_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Storyboard sb = TryFindResource("SettingsOpen") as Storyboard;
            sb.Begin();

            HomeGrid.Visibility = Visibility.Hidden;
            ExecutorGrid.Visibility = Visibility.Hidden;
            ScriptHubGrid.Visibility = Visibility.Hidden;
            GameHubGrid.Visibility = Visibility.Hidden;
            ToolsGrid.Visibility = Visibility.Hidden;
            SettingsGrid.Visibility = Visibility.Visible;

        }

        // Settings animations

        // API Selection button
        private void Border_MouseDown_1(object sender, MouseButtonEventArgs e)
        {
            Storyboard sb = TryFindResource("APISelection1") as Storyboard;
            sb.Begin();

            APISelection.Visibility = Visibility.Visible;
            GeneralOptions.Visibility = Visibility.Hidden;
            ThemeSelection.Visibility = Visibility.Hidden;
        }
        private void Border_MouseDown_2(object sender, MouseButtonEventArgs e)
        {
            Storyboard sb = TryFindResource("GeneralOptions1") as Storyboard;
            sb.Begin();
            APISelection.Visibility = Visibility.Hidden;
            GeneralOptions.Visibility = Visibility.Visible;
            ThemeSelection.Visibility = Visibility.Hidden;
        }
        private void Border_MouseDown_3(object sender, MouseButtonEventArgs e)
        {
            Storyboard sb = TryFindResource("ThemeSelection1") as Storyboard;
            sb.Begin();
            APISelection.Visibility = Visibility.Hidden;
            GeneralOptions.Visibility = Visibility.Hidden;
            ThemeSelection.Visibility = Visibility.Visible;
        }

        // TOP BAR FUNCTIONS //
        private void Mini(object sender, MouseButtonEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void ExitMD(object sender, MouseButtonEventArgs e)
        {
            this.Close(); // There will be a function that will run when the window closes, MainWin_Closing
        }

        private void MainWin_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!CloseCompleted)
            {
                FormFadeOut.Begin();
                e.Cancel = true;
            }
        }

        private void CloseWindow(object sender, EventArgs e)
        {
            CloseCompleted = true;
            // just in case
            WRDWrapper.Stop();
            Environment.Exit(0);
        }

        private void TextBlock_MouseDown(object sender, MouseButtonEventArgs e)
        {
            DragMove();
        }

        // HOME GRID FUNCTIONS //
        private void Border_MouseDown(object sender, MouseButtonEventArgs e)
        {
            byte[] succ = WebStuff.DownloadData("https://raw.githubusercontent.com/Avaluate/MainDabWeb/master/UpdateStuff/DiscordLink.txt");
            WebStuff.Dispose();
            string discord = Encoding.UTF8.GetString(succ);
            Process.Start(discord);
        }

        private void Help(object sender, MouseButtonEventArgs e)
        {
            Process.Start("https://maindab.gitbook.io/maindabdocs/");
        }

        private void Notice(object sender, RoutedEventArgs e)
        {
            string penis = WebStuff.DownloadString("https://raw.githubusercontent.com/Avaluate/MainDabWeb/master/UpdateStuff/Notice");
            NoticeBoard.Text = penis;
        }

        private void ChangelogBoard(object sender, RoutedEventArgs e)
        {
            string penis = WebStuff.DownloadString("https://raw.githubusercontent.com/Avaluate/MainDabWeb/master/UpdateStuff/Changelog");
            Changelog.Text = penis;
        }

        // EXECUTION GRID FUNCTIONS //
        private void Execute(object sender, MouseButtonEventArgs e)
        {
            Execution.ExecutionHandler.Execute(this.CurrentTabWithStuff().Text);
        }

        private void Inject(object sender, MouseButtonEventArgs e)
        {
            Process[] pname = Process.GetProcessesByName("RobloxPlayerBeta");
            if (IsInjected)
            {
                MessageBox.Show("The API has already been injected. Attempting to inject twice will result in a crash");
            }
            else if (InjectionInProgress)
            {
                MessageBox.Show("Injection is already in process");
            }
            else if (pname.Length > 0)
            {
                InjectionInProgress = true;

                if (Execution.SelectedAPI.API == "Selected API: WeAreDevs API")
                {
                    ShowWindow(GetConsoleWindow(), 5);
                    if (Execution.SelectedAPI.API == "Selected API: WeAreDevs API")
                    {
                        ShowWindow(GetConsoleWindow(), 5);
                        ExecutionHandler.Inject();
                    }
                }
            }
            else
            {
                MessageBox.Show("Please open Roblox first before attempting to inject");
            }
        }

        private void Clear(object sender, MouseButtonEventArgs e)
        {
            CurrentTabWithStuff().Text = "";
        }

        private void KillRoblox(object sender, MouseButtonEventArgs e)
        {
            if (MessageBox.Show("Are you sure you want to kill Roblox?", "MainDab", MessageBoxButton.YesNo) == MessageBoxResult.No) {}
            else
            {
                try
                {
                    foreach (Process proc in Process.GetProcessesByName("RobloxPlayerBeta"))
                    {
                        proc.Kill();
                        MessageBox.Show("Roblox process killed", "MainDab");
                    }
                }
                catch
                {
                    MessageBox.Show("Roblox process has already been killed, or Roblox isn't running.", "MainDab");
                }
            }
        }

        public static OpenFileDialog openfiledialog = new OpenFileDialog
        {
            Filter = "Text/Lua files (*.txt *.lua)|*.txt;*.lua|All files (*.*)|*.*",
            FilterIndex = 1,
            RestoreDirectory = true,
            Title = "Open file"
        };

        private void OpenFile(object sender, MouseButtonEventArgs e)
        {
            OpenFileDialog FL = new OpenFileDialog()
            {
                CheckFileExists = true,
                Filter = "Text/Lua files (*.txt *.lua)|*.txt;*.lua|All files (*.*)|*.*"
            };

            if (FL.ShowDialog() == true)
            {
                CurrentTabWithStuff().Text = File.ReadAllText(FL.FileName);
            }
        }

        private void SaveFile(object sender, MouseButtonEventArgs e)
        {
            var saveDialog = new SaveFileDialog
            {
                Title = "Save File",
                InitialDirectory = Paths.Base,
                Filter = "Text Files and Lua Files(*.txt *.lua) | *.txt; *.lua | All files(*.*) | *.*",
                FilterIndex = 1,
                RestoreDirectory = true
            };

            if (saveDialog.ShowDialog() == true) File.WriteAllText(saveDialog.FileName, CurrentTabWithStuff().Text);
        }
        private void SetAPI(object sender, RoutedEventArgs e)
        {
            string apishouldbe = Config.Current.DLL;

            if (!string.IsNullOrEmpty(apishouldbe))
            {
                CurrentAPILabel.Content = apishouldbe;
                Execution.SelectedAPI.API = apishouldbe;
            }
            else
            {
                CurrentAPILabel.Content = "Using WeAreDevs API";
                Execution.SelectedAPI.API = "Selected API: WeAreDevs API";
            }
        }

        private void StatusCheck(Object o)
        {
            Process[] pname = Process.GetProcessesByName("RobloxPlayerBeta");
            if (pname.Length > 0)
            {
                if (Execution.SelectedAPI.API == "Selected API: WeAreDevs API")
                {
                    if (WRDWrapper.IsStarted)
                    {
                        IsInjected = Execution.ExecutionHandler.IsInjected();
                        if (IsInjected)
                        {
                            ShowWindow(GetConsoleWindow(), 5); // wrd wants to hide it; however we want to show it for debugging
                            this.Dispatcher.Invoke(() =>
                            {
                                InjectionStatus.Content = "WeAreDevs injected";
                                InjectionStatus.Foreground = new SolidColorBrush(Color.FromRgb(0, 192, 140));
                            });
                        }
                        else // presumably injection is occuring
                        {
                            ShowWindow(GetConsoleWindow(), 5); // wrd wants to hide it; however we want to show it for debugging
                            this.Dispatcher.Invoke(() =>
                            {
                                InjectionStatus.Content = "WeAreDevs injection in progress";
                                InjectionStatus.Foreground = new SolidColorBrush(Color.FromRgb(170, 192, 0));
                            });
                        }
                    }
                    else
                    {
                        this.Dispatcher.Invoke(() =>
                        {
                            InjectionStatus.Content = "Awaiting injection";
                            InjectionStatus.Foreground = new SolidColorBrush(Color.FromRgb(192, 110, 0));
                        });
                    }
                }
            }
            else
            {
                // for WRD
                WRDWrapper.Stop();

                this.Dispatcher.Invoke(() =>
                {
                    InjectionStatus.Content = "Roblox not opened";
                    InjectionStatus.Foreground = new SolidColorBrush(Color.FromRgb(192, 0, 0));
                    InjectionInProgress = false;
                });
            }
        }

        private System.Threading.Timer StatusCheckTimer;
        private void StartStatusCheck(object sender, RoutedEventArgs e)
        {
            StatusCheckTimer = new System.Threading.Timer(StatusCheck, null, 1000, 1000);
        }


        // SCRIPTHUB GRID FUNCTIONS //
        public static readonly DependencyProperty ScriptStringVal = DependencyProperty.Register("ScriptString", typeof(ScriptDetails), typeof(TabThingy));

        public struct ScriptDetails // String for the script itself
        {
            public string ScriptExecute;
        }

        public ScriptDetails SetStringValue
        {
            get => (ScriptDetails)GetValue(ScriptStringVal);
            set => SetValue(ScriptStringVal, value);
        }


        // When the scripthub panel loads
        private void WrapPanel_LoadedAsync(object sender, RoutedEventArgs e)
        {

        }

        // TOOLS GRID FUNCTIONS //

        // Multi Roblox Instance
        private void Button_Click_3(object sender, RoutedEventArgs e)
        {
            if (File.Exists(Paths.Resolve("Applications\\MultipleRobloxInstances.exe")))
            {
                Process.Start(new ProcessStartInfo(Paths.Resolve("Applications\\MultipleRobloxInstances.exe")) { WorkingDirectory = Paths.Base });
            }
            else
            {
                MessageBox.Show("Downloading Multiple Roblox Instances. Click OK to continue.", "MainDab");

                WebStuff.DownloadFile("https://github.com/Avaluate/MultipleRobloxInstances/releases/download/v2.0/MultipleRobloxInstances.exe", Paths.Resolve("Applications\\MultipleRobloxInstances.exe"));
                WebStuff.Dispose();
                Process.Start(new ProcessStartInfo(Paths.Resolve("Applications\\MultipleRobloxInstances.exe")) { WorkingDirectory = Paths.Base });
                MessageBox.Show("Multiple Roblox downloaded and started!", "MainDab");
            }
        }

        // FPS unlocker
        private void Button_Click_2(object sender, RoutedEventArgs e)
        {
            if (File.Exists(Paths.Resolve("Applications\\rbxfpsunlocker.exe")))
            {
                Process.Start(new ProcessStartInfo(Paths.Resolve("Applications\\rbxfpsunlocker.exe")) { WorkingDirectory = Paths.Base });
            }
            else
            {
                MessageBox.Show("Downloading FPS Unlocker. Click OK to continue.", "MainDab");
                // Taken from https://github.com/axstin/rbxfpsunlocker
                WebStuff.DownloadFile("https://github.com/Avaluate/MainDabWeb/blob/master/rbxfpsunlocker.exe?raw=true", Paths.Resolve("Applications\\rbxfpsunlocker.exe"));
                WebStuff.Dispose();
                Process.Start(new ProcessStartInfo(Paths.Resolve("Applications\\rbxfpsunlocker.exe")) { WorkingDirectory = Paths.Base });
                MessageBox.Show("FPS unlocker downloaded and started!", "MainDab");
            }
        }

        // SETTINGS GRID FUNCTIONS //

        // WeAreDevs API selection
        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            Execution.SelectedAPI.API = "Selected API: WeAreDevs API";
            CurrentAPILabel.Content = "Using WeAreDevs API";
            Config.Current.DLL = "Selected API: WeAreDevs API";
            Config.Current.Save();
            MessageBox.Show("API set to WeAreDevs", "MainDab");
        }

        // Join Discord for help button
        private void DiscordLinkie(object sender, RoutedEventArgs e)
        {
            Process.Start("https://maindab.org/discord");
        }

        // General options //
        private void TopmostFunc(object sender, RoutedEventArgs e)
        {
            Config config = Config.Current;
            config.TopMost = !config.TopMost;
            config.Save();

            if (config.TopMost)
            {
                TopMostButton.Background = new SolidColorBrush(Color.FromArgb(20, 11, 47, 199));
                TopMostButton.Content = "Enabled";
                Topmost = true;
            }
            else
            {
                TopMostButton.Background = new SolidColorBrush(Color.FromArgb(20, 33, 33, 33));
                TopMostButton.Content = "Disabled";
                Topmost = false;
            }
        }
        private void TopmostFuncSetting(object sender, RoutedEventArgs e)
        {
            if (Config.Current.TopMost)
            {
                TopMostButton.Content = "Enabled";
                TopMostButton.Background = new SolidColorBrush(Color.FromArgb(20, 11, 47, 199));
                Topmost = true;
            }
        }
        private void DiscordRPCFunc(object sender, RoutedEventArgs e)
        {
            Config config = Config.Current;
            config.DiscordRPC = !config.DiscordRPC;
            config.Save();

            if (config.DiscordRPC)
            {
                DiscordRPCButton.Content = "Enabled";
                DiscordRPCButton.Background = new SolidColorBrush(Color.FromArgb(20, 11, 47, 199));
                MessageBox.Show("Discord RPC enabled, MainDab will now close. Please reopen MainDab to apply settings.", "MainDab");
            }
            else
            {
                DiscordRPCButton.Background = new SolidColorBrush(Color.FromArgb(20, 33, 33, 33));
                DiscordRPCButton.Content = "Disabled";
                MessageBox.Show("Discord RPC disabled, MainDab will now close. Please reopen MainDab to apply settings.", "MainDab");
            }

            Environment.Exit(0);
        }
        private void DiscordRPCSetting(object sender, RoutedEventArgs e)
        {
            if (Config.Current.DiscordRPC)
            {
                DiscordRPCButton.Content = "Enabled";
                DiscordRPCButton.Background = new SolidColorBrush(Color.FromArgb(20, 11, 47, 199));
                DiscordRPC();
            }
        }

        private void UseCustomTheme(object sender, RoutedEventArgs e)
        {
            if (IsDefaultTheme == false)
            {
                Config config = Config.Current;
                config.IsDefaultTheme = false;
                config.Theme.TopLeftBorderColour = LeftRGB;
                config.Theme.BottomRightBorderColour = RightRGB;
                config.Theme.BackgroundImageURL = BGImageURL;
                config.Theme.BackgroundImageTransparency = BGTransparency;
                config.Save();
            }

            MessageBox.Show("Theme settings saved!", "MainDab");
        }
        private void ResetTheme(object sender, RoutedEventArgs e)
        {
            IsDefaultTheme = true;
            Config.Current.IsDefaultTheme = true;
            Config.Current.Save();
            MessageBox.Show("Theme settings reset! Please reopen MainDab.", "MainDab");
        }

        // Theme options //
        private void ThemeApply(object sender, RoutedEventArgs e)
        {
            try
            {
                // Border first
                var conv = new ColorConverter();
                var left = (Color)conv.ConvertFrom(LeftGradient.Text);
                var right = (Color)conv.ConvertFrom(RightGradient.Text);
                LinearGradientBrush brushy = new LinearGradientBrush();
                brushy.StartPoint = new Point(0, 0);
                brushy.EndPoint = new Point(1, 1);
                brushy.GradientStops.Add(new GradientStop(left, 0.0));
                brushy.GradientStops.Add(new GradientStop(right, 1.0));
                WindowBorder.BorderBrush = brushy;

                // Image now alongside transparency
                float transparencyval = float.Parse(ImageTransparency.Text);
                transparencyval = transparencyval / 100;
                ImageBrush bb = new ImageBrush();
                Image image = new Image();
                image.Source = new BitmapImage(
                    new Uri(
                       ImageLink.Text));
                image.Opacity = transparencyval;
                bb.ImageSource = image.Source;
                bb.Opacity = transparencyval;
                MainGrid.Background = bb;
                MainGrid.Background.Opacity = transparencyval;

                // If user wants to set it as default theme
                IsDefaultTheme = false;
                LeftRGB = LeftGradient.Text;
                RightRGB = RightGradient.Text;
                BGImageURL = ImageLink.Text;
                BGTransparency = ImageTransparency.Text;

                MessageBox.Show("Theme set!", "MainDab");
            }
            catch
            {
                MessageBox.Show("Did you put in the right hex code format and image url?", "MainDab");
            }

        }

        private void ThemeDemo1(object sender, RoutedEventArgs e)
        {
            LeftGradient.Text = "#4C464646";
            RightGradient.Text = "#4C464646";
            ImageTransparency.Text = "20";
            CreatorName.Text = "Main_EX";
            ImageLink.Text = "https://art.pixilart.com/b7875a3999e9a79.gif";
            var conv = new BrushConverter();
            WindowBorder.BorderBrush = (Brush)conv.ConvertFrom("#4C464646");
            ImageBrush bb = new ImageBrush();
            Image image = new Image();
            image.Source = new BitmapImage(
                new Uri(
                   "https://art.pixilart.com/b7875a3999e9a79.gif"));
            image.Opacity = 0.2;
            bb.ImageSource = image.Source;
            bb.Opacity = 0.2;
            MainGrid.Background = bb;
            MainGrid.Background.Opacity = 0.2;

            IsDefaultTheme = false;
            LeftRGB = "#4C464646";
            RightRGB = "#4C464646";
            BGImageURL = "https://art.pixilart.com/b7875a3999e9a79.gif";
            BGTransparency = "20";
        }

        private void ThemeListBox_Loaded(object sender, RoutedEventArgs e)
        {
            string[] fileEntries = Directory.GetFiles(Paths.Resolve("Themes")); // Get stuff from folder
            foreach (string fileName in fileEntries)
                ThemeListBox.Items.Add(Path.GetFileName(fileName));
        }

        private void ListBoxSelect(object sender, SelectionChangedEventArgs e) // When something is selected on the list
        {
            object item = ThemeListBox.SelectedItem;

            if (item == null)
            {

            }
            else
            {
                string filepath = item.ToString();
                filepath = Paths.Resolve("Themes\\" + filepath);
                try
                {
                    var theme = JsonConvert.DeserializeObject<ThemeSettings>(File.ReadAllText(filepath));

                    // Declare
                    var conv = new ColorConverter();

                    // Name
                    CreatorName.Text = theme.MadeBy;

                    // Border setting first
                    var left = (Color)conv.ConvertFrom(theme.TopLeftBorderColour);
                    var right = (Color)conv.ConvertFrom(theme.BottomRightBorderColour);

                    LeftGradient.Text = theme.TopLeftBorderColour;
                    RightGradient.Text = theme.BottomRightBorderColour;

                    // Actual setting
                    LinearGradientBrush brushy = new LinearGradientBrush();
                    brushy.StartPoint = new Point(0, 0);
                    brushy.EndPoint = new Point(1, 1);
                    brushy.GradientStops.Add(new GradientStop(left, 0.0));
                    brushy.GradientStops.Add(new GradientStop(right, 1.0));
                    WindowBorder.BorderBrush = brushy;

                    // Image transparency
                    float transparencyval = float.Parse(theme.BackgroundImageTransparency);
                    ImageTransparency.Text = transparencyval.ToString();

                    transparencyval = transparencyval / 100;

                    // Image stuff
                    ImageBrush bb = new ImageBrush();
                    Image image = new Image();

                    image.Source = new BitmapImage(new Uri(theme.BackgroundImageURL));
                    image.Opacity = transparencyval; // Just in case
                    ImageLink.Text = theme.BackgroundImageURL;

                    bb.ImageSource = image.Source;
                    bb.Opacity = transparencyval; // Just in case

                    MainGrid.Background = bb;
                    MainGrid.Background.Opacity = transparencyval; // Just in case

                    // Default theme
                    IsDefaultTheme = false;
                    LeftRGB = theme.TopLeftBorderColour;
                    RightRGB = theme.BottomRightBorderColour;
                    BGImageURL = theme.BackgroundImageURL;
                    BGTransparency = theme.BackgroundImageTransparency;

                    //MessageBox.Show("Theme set!", "MainDab");
                }
                catch
                {
                    // MessageBox.Show("The theme file is invalid!", "MainDab");
                }
            }
        }

        private void ThemeSave(object sender, RoutedEventArgs e)
        {
            var theme = new ThemeSettings
            {
                MadeBy = CreatorName.Text,
                TopLeftBorderColour = LeftGradient.Text,
                BottomRightBorderColour = RightGradient.Text,
                BackgroundImageURL = ImageLink.Text,
                BackgroundImageTransparency = ImageTransparency.Text
            };

            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Filter = "JSON file (*.json)|*.json";
            if (saveFileDialog.ShowDialog() == true)
                File.WriteAllText(saveFileDialog.FileName, JsonConvert.SerializeObject(theme, Newtonsoft.Json.Formatting.Indented));
        }

        private void ThemeDownload(object sender, RoutedEventArgs e)
        {
            ThemeListBox.Items.Clear();
            DownloadMessage.Visibility = Visibility.Visible;
            if (!Directory.Exists(Paths.Resolve("Themes")))
            {
                Directory.CreateDirectory(Paths.Resolve("Themes")); // just checking, just checking.
            }
            string[] fileEntriesasdasd = Directory.GetFiles(Paths.Resolve("Themes"));
            foreach (string fileNameb in fileEntriesasdasd)
                ThemeListBox.Items.Add(Path.GetFileName(fileNameb));

            new Thread(() =>
            {
                Thread.CurrentThread.IsBackground = true;
                this.Dispatcher.Invoke(() =>
                {
                    DownloadMessageTextBox.Text = "Downloading themes from theme repository...";

                    Storyboard sb = TryFindResource("FadeInListBox") as Storyboard;
                    sb.Begin();

                });
                var json = WebStuff.DownloadString("https://raw.githubusercontent.com/Avaluate/MainDabWeb/master/UpdateStuff/ThemeList.json");
                dynamic dsfadfasdf = JsonConvert.DeserializeObject(json);
                foreach (var item in dsfadfasdf)
                {
                    string FileName = item.filename;
                    string URL = item.themeurl;
                    if (File.Exists(Paths.Resolve("Themes\\" + FileName)))
                    {
                        File.Delete(Paths.Resolve("Themes\\" + FileName)); // Update themes
                    }
                    WebStuff.DownloadFile(URL, Paths.Resolve("Themes\\" + FileName));
                    this.Dispatcher.Invoke(() =>
                    {
                        if (ThemeListBox.Items.Contains(FileName))
                        {
                            // Do nothing
                        }
                        else
                        {
                            ThemeListBox.Items.Add(FileName);
                        }
                    });
                }
                this.Dispatcher.Invoke(() =>
                {
                    DownloadMessageTextBox.Text = "Download completed!";
                    Storyboard sb = TryFindResource("FadeOutListBox") as Storyboard;
                    sb.Completed += new EventHandler(Done);
                    sb.Begin();
                });
            }).Start();
        }

        private void Done(object sender, EventArgs e)
        {
            DownloadMessage.Visibility = Visibility.Hidden; // For the animation
        }

        private void LoadingScreenLoaded(object sender, RoutedEventArgs e) { }
        private void GeneralScriptSearch_GotFocus(object sender, RoutedEventArgs e)
        {
            if (GeneralScriptSearch.Text == "Search for a script here")
            {
                GeneralScriptSearch.Text = "";
                GeneralScriptSearch.CaretBrush = new SolidColorBrush(Color.FromArgb(100, 137, 137, 137));
            }
        }
        private void GeneralScriptSearch_GotFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (GeneralScriptSearch.Text == "Search for a script here")
            {
                GeneralScriptSearch.Text = "";
                GeneralScriptSearch.CaretBrush = new SolidColorBrush(Color.FromArgb(100, 137, 137, 137));
            }
        }

        private void GeneralScriptSearch_LostFocus(object sender, RoutedEventArgs e)
        {
            if (GeneralScriptSearch.Text == "")
            {
                GeneralScriptSearch.Text = "Search for a script here";
                GeneralScriptSearch.CaretBrush = new SolidColorBrush(Color.FromArgb(0, 137, 137, 137));
            }
        }

        private void GeneralScriptSearch_LostFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (GeneralScriptSearch.Text == "")
            {
                GeneralScriptSearch.Text = "Search for a script here";
                GeneralScriptSearch.CaretBrush = new SolidColorBrush(Color.FromArgb(0, 137, 137, 137));
            }
        }

        private void WP1_LoadedAsync(object sender, RoutedEventArgs e) { }


        private void GameScriptSearch_GotFocus(object sender, RoutedEventArgs e)
        {
            if (GameScriptSearch.Text == "Search for a script here")
            {
                GameScriptSearch.Text = "";
                GameScriptSearch.CaretBrush = new SolidColorBrush(Color.FromArgb(100, 137, 137, 137));
            }
        }

        private void GameScriptSearch_GotFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (GameScriptSearch.Text == "Search for a script here")
            {
                GameScriptSearch.Text = "";
                GameScriptSearch.CaretBrush = new SolidColorBrush(Color.FromArgb(100, 137, 137, 137));
            }
        }

        private void GameScriptSearch_LostFocus(object sender, RoutedEventArgs e)
        {
            if (GameScriptSearch.Text == "")
            {
                GameScriptSearch.Text = "Search for a script here";
                GameScriptSearch.CaretBrush = new SolidColorBrush(Color.FromArgb(0, 137, 137, 137));
            }
        }

        private void GameScriptSearch_LostFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (GameScriptSearch.Text == "")
            {
                GameScriptSearch.Text = "Search for a script here";
                GameScriptSearch.CaretBrush = new SolidColorBrush(Color.FromArgb(0, 137, 137, 137));
            }
        }

        private void GameHubOpen(object sender, MouseButtonEventArgs e)
        {
            Storyboard sb = TryFindResource("GameHubOpen") as Storyboard;
            sb.Begin();

            HomeGrid.Visibility = Visibility.Hidden;
            ExecutorGrid.Visibility = Visibility.Hidden;
            ScriptHubGrid.Visibility = Visibility.Hidden;
            GameHubGrid.Visibility = Visibility.Visible;
            ToolsGrid.Visibility = Visibility.Hidden;
            CustomisationGrid.Visibility = Visibility.Hidden;
            SettingsGrid.Visibility = Visibility.Hidden;
        }

        private void HomeRadioButtonClick(object sender, RoutedEventArgs e)
        {
            // This is pretty damn stupid to do but oh well
            HomeGrid.Visibility = Visibility.Visible;
            ExecutorGrid.Visibility = Visibility.Hidden;
            ScriptHubGrid.Visibility = Visibility.Hidden;
            GameHubGrid.Visibility = Visibility.Hidden;
            ToolsGrid.Visibility = Visibility.Hidden;
            CustomisationGrid.Visibility = Visibility.Hidden;
            SettingsGrid.Visibility = Visibility.Hidden;
        }

        private void ExecutorRadioButtonClick(object sender, RoutedEventArgs e)
        {
            // This is pretty damn stupid to do but oh well
            HomeGrid.Visibility = Visibility.Hidden;
            ExecutorGrid.Visibility = Visibility.Visible;
            ScriptHubGrid.Visibility = Visibility.Hidden;
            GameHubGrid.Visibility = Visibility.Hidden;
            ToolsGrid.Visibility = Visibility.Hidden;
            CustomisationGrid.Visibility = Visibility.Hidden;
            SettingsGrid.Visibility = Visibility.Hidden;
        }

        private void ScriptHubRadioButtonClick(object sender, RoutedEventArgs e)
        {
            if (IsScriptHubOpened == false)
            {
                IsScriptHubOpened = true;
                WP.Children.Clear();
                foreach (var scriptData in scripts)
                {
                    var obj = new TabThingy
                    {
                        Script = (ScriptHub.ScriptData)scriptData
                    };
                    // Functions for buttons
                    obj.Executed += (_, _) => Execution.ExecutionHandler.Execute(obj.Script.Script);
                    obj.CopyScript += (_, _) => Clipboard.SetDataObject(obj.Script.Script);
                    WP.Children.Add(obj); // Add objects into scripthub panel
                }
            }


            // This is pretty damn stupid to do but oh well
            HomeGrid.Visibility = Visibility.Hidden;
            ExecutorGrid.Visibility = Visibility.Hidden;
            ScriptHubGrid.Visibility = Visibility.Visible;
            GameHubGrid.Visibility = Visibility.Hidden;
            ToolsGrid.Visibility = Visibility.Hidden;
            CustomisationGrid.Visibility = Visibility.Hidden;
            SettingsGrid.Visibility = Visibility.Hidden;
        }

        private void GameHubRadioButtonClick(object sender, RoutedEventArgs e)
        {
            if (IsGameHubOpened == false)
            {
                IsGameHubOpened = true;
                WP1.Children.Clear();
                foreach (var scriptData in gamescripts)
                {
                    var obj = new GameTab()
                    {
                        Script = (ScriptHub.GameScriptData)scriptData
                    };
                    // Functions for buttons
                    obj.Executed += (_, _) => Execution.ExecutionHandler.Execute(obj.Script.Script);
                    obj.CopyScript += (_, _) => Clipboard.SetText(obj.Script.Script);
                    WP1.Children.Add(obj); // Add objects into scripthub panel
                }
            }


            // This is pretty damn stupid to do but oh well
            HomeGrid.Visibility = Visibility.Hidden;
            ExecutorGrid.Visibility = Visibility.Hidden;
            ScriptHubGrid.Visibility = Visibility.Hidden;
            GameHubGrid.Visibility = Visibility.Visible;
            ToolsGrid.Visibility = Visibility.Hidden;
            CustomisationGrid.Visibility = Visibility.Hidden;
            SettingsGrid.Visibility = Visibility.Hidden;
        }

        private void ToolsRadioButtonClick(object sender, RoutedEventArgs e)
        {
            // This is pretty damn stupid to do but oh well
            HomeGrid.Visibility = Visibility.Hidden;
            ExecutorGrid.Visibility = Visibility.Hidden;
            ScriptHubGrid.Visibility = Visibility.Hidden;
            GameHubGrid.Visibility = Visibility.Hidden;
            ToolsGrid.Visibility = Visibility.Visible;
            CustomisationGrid.Visibility = Visibility.Hidden;
            SettingsGrid.Visibility = Visibility.Hidden;
        }

        private void SettingsRadioButtonClick(object sender, RoutedEventArgs e)
        {
            // This is pretty damn stupid to do but oh well
            HomeGrid.Visibility = Visibility.Hidden;
            ExecutorGrid.Visibility = Visibility.Hidden;
            ScriptHubGrid.Visibility = Visibility.Hidden;
            GameHubGrid.Visibility = Visibility.Hidden;
            ToolsGrid.Visibility = Visibility.Hidden;
            CustomisationGrid.Visibility = Visibility.Hidden;
            SettingsGrid.Visibility = Visibility.Visible;
        }

        private void HomeRadioButtonLoaded(object sender, RoutedEventArgs e)
        {
            HomeRadioButton.IsChecked = true;
        }

        private void SearchGameHub(object sender, RoutedEventArgs e)
        {
            new Thread(() =>
            {
                this.Dispatcher.Invoke(() =>
                {
                    WP1.Children.Clear();

                    foreach (var scriptData in gamescripts)
                    {
                        var obj = new GameTab
                        {
                            Script = (ScriptHub.GameScriptData)scriptData
                        };

                        if (GameScriptSearch.Text == "" | GameScriptSearch.Text == "Search for a script here" | string.IsNullOrEmpty(GameScriptSearch.Text))
                        {
                            // Functions for buttons
                            obj.Executed += (_, _) => Execution.ExecutionHandler.Execute(obj.Script.Script);
                            obj.CopyScript += (_, _) => Clipboard.SetText(obj.Script.Script);
                            WP1.Children.Add(obj); // Add objects into scripthub panel
                        }

                        else if (obj.ScriptTitle.Content.ToString().ToLower().Contains(GameScriptSearch.Text.ToLower()) == true | obj.Description.Text.ToString().ToLower().Contains(GameScriptSearch.Text.ToLower()) == true | obj.Credit.Content.ToString().ToLower().Contains(GameScriptSearch.Text.ToLower()) == true)
                        {
                            // Functions for buttons
                            obj.Executed += (_, _) => Execution.ExecutionHandler.Execute(obj.Script.Script);
                            obj.CopyScript += (_, _) => Clipboard.SetText(obj.Script.Script);
                            WP1.Children.Add(obj); // Add objects into scripthub panel
                        }
                    }
                });
            })
            { }.Start();
        }

        private void MainWin_KeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.IsKeyDown(Key.F5))
            {
                if (BlurTextbox.Visibility == Visibility.Visible)
                {
                    BlurTextbox.Visibility = Visibility.Hidden;
                }
                else
                {
                    BlurTextbox.Visibility = Visibility.Visible;
                }
            }
        }

        private void SearchScriptHub(object sender, RoutedEventArgs e)
        {
            if (IsScriptHubOpened == true)
            {
                new Thread(() =>
                {
                    this.Dispatcher.Invoke(() => // Prevent error from this being done on "another thread"
                    {
                        WP.Children.Clear();

                        foreach (var scriptData in scripts)
                        {
                            var obj = new TabThingy
                            {
                                Script = (ScriptHub.ScriptData)scriptData
                            };

                            if (GeneralScriptSearch.Text == "" | GeneralScriptSearch.Text == "Search for a script here" | string.IsNullOrEmpty(GeneralScriptSearch.Text))
                            {
                                // Functions for buttons
                                obj.Executed += (_, _) => Execution.ExecutionHandler.Execute(obj.Script.Script);
                                obj.CopyScript += (_, _) => Clipboard.SetText(obj.Script.Script);
                                WP.Children.Add(obj); // Add objects into scripthub panel
                            }

                            else if (obj.ScriptTitle.Content.ToString().ToLower().Contains(GeneralScriptSearch.Text.ToLower()) == true || obj.Description.Text.ToString().ToLower().Contains(GeneralScriptSearch.Text.ToLower()) == true || obj.Credit.Content.ToString().ToLower().Contains(GeneralScriptSearch.Text.ToLower()) == true)
                            {
                                // Functions for buttons
                                obj.Executed += (_, _) => Execution.ExecutionHandler.Execute(obj.Script.Script);
                                obj.CopyScript += (_, _) => Clipboard.SetText(obj.Script.Script);
                                WP.Children.Add(obj); // Add objects into scripthub panel
                            }

                        }
                        GC.Collect();

                    });

                })

                { }.Start();
            }
        }

        private void CustomisationRadioButtonClick(object sender, RoutedEventArgs e)
        {
            HomeGrid.Visibility = Visibility.Hidden;
            ExecutorGrid.Visibility = Visibility.Hidden;
            ScriptHubGrid.Visibility = Visibility.Hidden;
            GameHubGrid.Visibility = Visibility.Hidden;
            ToolsGrid.Visibility = Visibility.Hidden;
            CustomisationGrid.Visibility = Visibility.Visible;
            SettingsGrid.Visibility = Visibility.Hidden;
        }

        private void WRDStatus_Loaded_1(object sender, RoutedEventArgs e)
        {
            string WRDStatusDl = WebStuff.DownloadString("https://cdn.wearedevs.net/software/jjsploit/tauri.json");
            dynamic WRDStatusFormat = JsonConvert.DeserializeObject(WRDStatusDl);
            bool IsWRDPatched = WRDStatusFormat.patched;

            WRDStatusTextFromWe.Text = $"Message from WRD: {WRDStatusFormat.serverMessage}";

            if (!IsWRDPatched) // not patch
            {
                WRDStatus.Fill = new SolidColorBrush(Color.FromRgb(40, 195, 126));
                WRDStatusText.Text = "Unpatched and working!";
            }
            else
            {
                WRDStatus.Fill = new SolidColorBrush(Color.FromRgb(255, 30, 30));
                WRDStatusText.Text = "Currently patched";
            }
        }

        private void JoinTelegramGroup(object sender, MouseButtonEventArgs e)
        {
            Process.Start("https://t.me/maindabnow");
        }

        private void OpenGitHub(object sender, MouseButtonEventArgs e)
        {
            Process.Start("https://github.com/Avaluate/MainDab");
        }
    }
}