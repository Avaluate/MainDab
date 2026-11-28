using System;
using System.IO;

namespace MainDabRedo
{
    // The WeAreDevs API DLL moves the process working directory to its own workspace and keeps it there,
    // so anything MainDab owns has to be resolved against the directory the executable lives in instead.
    internal static class Paths
    {
        internal static readonly string Base = AppDomain.CurrentDomain.BaseDirectory;

        internal static string Resolve(string relative) => Path.Combine(Base, relative);
    }
}
