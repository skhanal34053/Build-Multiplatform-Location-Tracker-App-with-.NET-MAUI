using System;
using System.IO;

namespace LocationTracker.Utilities
{
    public static class StartupLogger
    {
        private static readonly object _lock = new object();

        private static string LogFilePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LocationTracker", "startup.log");

        public static void Append(string message)
        {
            try
            {
                lock (_lock)
                {
                    var dir = Path.GetDirectoryName(LogFilePath);
                    if (!Directory.Exists(dir!)) Directory.CreateDirectory(dir!);
                    File.AppendAllText(LogFilePath, $"[{DateTime.UtcNow:O}] {message}\r\n");
                }
            }
            catch { /* Always swallow here to avoid adding new failures */ }
        }

        public static void AppendException(Exception ex)
        {
            try
            {
                Append($"EXCEPTION: {ex}");
            }
            catch { }
        }
    }
}
