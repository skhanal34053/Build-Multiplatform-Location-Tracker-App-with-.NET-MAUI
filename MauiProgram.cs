using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls.Hosting;
using Microsoft.Maui.Hosting;
using LocationTracker.Services;

namespace LocationTracker
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            try
            {
                var builder = MauiApp.CreateBuilder();
                LocationTracker.Utilities.StartupLogger.Append("MauiProgram: Builder initialized");
                builder
                    .UseMauiApp<App>();

                // Phase 4: Maps enabled for iOS/Android only (Windows has issues in self-contained mode)
#if !WINDOWS
                builder.UseMauiMaps();
#endif

#if DEBUG
                builder.Logging.AddDebug();
                builder.Logging.SetMinimumLevel(LogLevel.Debug);
#endif

                // Register pages and services
                builder.Services.AddSingleton<MainPage>();

                // Register database service as singleton (one instance for the entire app lifetime)
                builder.Services.AddSingleton<DatabaseService>();

                // Register location service as singleton
                builder.Services.AddSingleton<LocationService>();

                var app = builder.Build();
                LocationTracker.Utilities.StartupLogger.Append("MauiProgram: Builder built application");

                // Log successful initialization and register global handlers to catch unhandled exceptions
                var logger = app.Services.GetRequiredService<ILogger<App>>();
                logger.LogInformation("MauiProgram initialized successfully");
                LocationTracker.Utilities.StartupLogger.Append("MauiProgram: initialization complete");

                // Register global unhandled exception handlers to prevent silent crashes
                AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                {
                    try
                    {
                        logger?.LogCritical(e.ExceptionObject as Exception, "AppDomain unhandled exception");
                        System.Diagnostics.Debug.WriteLine($"UNHANDLED EXCEPTION: {e.ExceptionObject}");
                    }
                    catch { }
                };

                TaskScheduler.UnobservedTaskException += (s, e) =>
                {
                    try
                    {
                        logger?.LogCritical(e.Exception, "UnobservedTaskException");
                        System.Diagnostics.Debug.WriteLine($"UNOBSERVED TASK EXCEPTION: {e.Exception}");
                        e.SetObserved();
                    }
                    catch { }
                };

                // Additional Windows-specific diagnostics
                if (OperatingSystem.IsWindows())
                {
                    logger?.LogInformation("Running on Windows — map control initialization is disabled by default to prevent silent crashes in unpackaged apps");
                }

                return app;
            }
            catch (Exception ex)
            {
                // Crash-proof: Log the error before it becomes silent
                System.Diagnostics.Debug.WriteLine($"CRITICAL ERROR in MauiProgram.CreateMauiApp: {ex}");
                Console.WriteLine($"CRITICAL ERROR in MauiProgram.CreateMauiApp: {ex}");
                throw; // Re-throw to see the actual error
            }
        }
    }
}
