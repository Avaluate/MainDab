using MainDabRedo.Execution.WRD;
using System;
using System.Diagnostics;
using System.Windows;

namespace MainDabRedo.Execution
{
    class ExecutionHandler
    {
        public static bool Inject()
        {
            if (SelectedAPI.API == "Selected API: WeAreDevs API")
            {
                try
                {
                    string Error = WRDWrapper.Inject();
                    if (Error == null)
                    {
                        return true;
                    }

                    MessageBox.Show($"WRD injection failed: {Error}");
                    return false;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"error during injection: {ex.Message}");
                    return false;
                }
            }
            else
            {
                return false;
            }
        }

        public static void Execute(string script)
        {
            Process[] pname = Process.GetProcessesByName("RobloxPlayerBeta");
            if (pname.Length < 1) // If Roblox is not running
            {
                MessageBox.Show("Please run Roblox first before attempting to inject");
                return;
            }

            if (SelectedAPI.API == "Selected API: WeAreDevs API")
            {
                if (!WRDWrapper.IsStarted)
                {
                    MessageBox.Show("Please begin WRD injection first before attempting to execute a script");
                    return;
                }

                try
                {
                    WRDWrapper.Execute(script);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"error during execution: {ex.Message}");
                }
            }
        }

        public static bool IsInjected()
        {
            if (SelectedAPI.API == "Selected API: WeAreDevs API")
            {
                try
                {
                    return WRDWrapper.IsInjected();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error while checking for isinjected res: {ex}");
                    return false;
                }
            }
            else
            {
                return false;
            }
        }

        public static void Stop()
        {
            if (SelectedAPI.API == "Selected API: WeAreDevs API")
            {
                WRDWrapper.Stop();
            }
        }
    }
}
