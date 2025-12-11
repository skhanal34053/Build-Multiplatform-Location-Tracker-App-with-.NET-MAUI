using Microsoft.Extensions.Logging;

namespace LocationTracker
{
    public partial class App : Application
    {
        private readonly ILogger<App>? _logger;

        public App(ILogger<App>? logger = null)
        {
            try
            {
                _logger = logger;
                _logger?.LogInformation("App constructor called");
                LocationTracker.Utilities.StartupLogger.Append("App: constructor called");

                InitializeComponent();

                _logger?.LogInformation("App initialized successfully");
                LocationTracker.Utilities.StartupLogger.Append("App: initialized successfully");
            }
            catch (Exception ex)
            {
                // Crash-proof: Capture initialization errors
                System.Diagnostics.Debug.WriteLine($"CRITICAL ERROR in App constructor: {ex}");
                _logger?.LogError(ex, "Failed to initialize App");
                throw;
            }
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            try
            {
                _logger?.LogInformation("CreateWindow called");
                return new Window(new AppShell());
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error in CreateWindow");
                System.Diagnostics.Debug.WriteLine($"ERROR in CreateWindow: {ex}");
                throw;
            }
        }

        protected override void OnStart()
        {
            try
            {
                base.OnStart();
                _logger?.LogInformation("App OnStart called");
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error in OnStart");
                System.Diagnostics.Debug.WriteLine($"ERROR in OnStart: {ex}");
            }
        }

        protected override void OnResume()
        {
            try
            {
                base.OnResume();
                _logger?.LogInformation("App OnResume called");
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error in OnResume");
                System.Diagnostics.Debug.WriteLine($"ERROR in OnResume: {ex}");
            }
        }

        protected override void OnSleep()
        {
            try
            {
                base.OnSleep();
                _logger?.LogInformation("App OnSleep called");
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error in OnSleep");
                System.Diagnostics.Debug.WriteLine($"ERROR in OnSleep: {ex}");
            }
        }
    }
}
