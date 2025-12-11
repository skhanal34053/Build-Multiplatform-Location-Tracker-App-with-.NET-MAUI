using Microsoft.UI.Xaml;

namespace LocationTracker.WinUI
{
    public partial class App : MauiWinUIApplication
    {
        public App()
        {
            try
            {
                // Add global exception handler
                AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
                TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

                WriteLog("Windows App constructor called");
                System.Diagnostics.Debug.WriteLine("Windows App constructor called");
                this.InitializeComponent();
                WriteLog("Windows App InitializeComponent completed");
            }
            catch (Exception ex)
            {
                WriteLog($"CRITICAL ERROR in Windows App constructor: {ex}");
                System.Diagnostics.Debug.WriteLine($"CRITICAL ERROR in Windows App constructor: {ex}");
                throw;
            }
        }

        private void OnUnhandledException(object sender, System.UnhandledExceptionEventArgs e)
        {
            var ex = e.ExceptionObject as Exception;
            WriteLog($"UNHANDLED EXCEPTION: {ex?.ToString() ?? "Unknown error"}");
            System.Diagnostics.Debug.WriteLine($"UNHANDLED EXCEPTION: {ex}");
        }

        private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            WriteLog($"UNOBSERVED TASK EXCEPTION: {e.Exception}");
            System.Diagnostics.Debug.WriteLine($"UNOBSERVED TASK EXCEPTION: {e.Exception}");
            e.SetObserved();
        }

        private static void WriteLog(string message)
        {
            try
            {
                var logPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LocationTracker_log.txt");
                File.AppendAllText(logPath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {message}\n");
            }
            catch
            {
                // Ignore logging errors
            }
        }

        protected override MauiApp CreateMauiApp()
        {
            try
            {
                WriteLog("Windows CreateMauiApp called");
                System.Diagnostics.Debug.WriteLine("Windows CreateMauiApp called");
                var app = MauiProgram.CreateMauiApp();
                WriteLog("MauiProgram.CreateMauiApp completed successfully");
                return app;
            }
            catch (Exception ex)
            {
                WriteLog($"CRITICAL ERROR in Windows CreateMauiApp: {ex}");
                System.Diagnostics.Debug.WriteLine($"CRITICAL ERROR in Windows CreateMauiApp: {ex}");
                throw;
            }
        }
    }
}
