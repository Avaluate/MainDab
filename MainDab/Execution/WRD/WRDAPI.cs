using System;
using System.Runtime.InteropServices;

namespace MainDabRedo.Execution.WRD
{
    public class WRDAPI
    {
        // Imports
        [DllImport("kernel32.dll")]
        static extern IntPtr GetConsoleWindow();

        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr hWnd, int nCmdShow); // show = 5, hide = 0

        [DllImport("wearedevs_exploit_api.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern byte initialize();

        [DllImport("wearedevs_exploit_api.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool isAttached();

        [DllImport("wearedevs_exploit_api.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern void execute([MarshalAs(UnmanagedType.LPStr)] string script);

        // because WRD will forcefully reset the title somehow
        private static void SetConsoleTitle()
        {
            Console.Title = "MainDab";
        }

        public static void Initialize()
        {
            initialize();
            ShowWindow(GetConsoleWindow(), 5);
            SetConsoleTitle();
        }

        public static void Execute(String Script)
        {
            execute(Script);
            ShowWindow(GetConsoleWindow(), 5);
            SetConsoleTitle();
        }

        public static bool IsInjected()
        {
            ShowWindow(GetConsoleWindow(), 5);
            SetConsoleTitle();
            if (isAttached()) { return true; }
            return false;
        }
    }
}
