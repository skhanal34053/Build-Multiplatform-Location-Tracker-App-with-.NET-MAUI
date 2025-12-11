namespace LocationTracker
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            try
            {
                InitializeComponent();
                System.Diagnostics.Debug.WriteLine("AppShell initialized successfully");
                LocationTracker.Utilities.StartupLogger.Append("AppShell: initialized");
                this.PropertyChanged += AppShell_PropertyChanged;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"CRITICAL ERROR in AppShell: {ex}");
                throw;
            }
        }

        private void AppShell_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(this.FlyoutIsPresented) && this.FlyoutIsPresented)
            {
                UpdateMenuStates();
            }
        }

        private void UpdateMenuStates()
        {
            try
            {
                var page = Shell.Current.CurrentPage as MainPage;
                if (page != null)
                {
                    StartTrackingMenuItem.IsEnabled = !page.IsTracking;
                    StopTrackingMenuItem.IsEnabled = page.IsTracking;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"UpdateMenuStates failed: {ex}");
            }
        }

        private async void OnFlyoutStartTrackingClicked(object sender, EventArgs e)
        {
            try
            {
                var page = Shell.Current.CurrentPage as MainPage;
                if (page != null)
                {
                    page.ShellStartTracking();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Flyout StartTracking failed: {ex}");
            }
        }

        private async void OnFlyoutStopTrackingClicked(object sender, EventArgs e)
        {
            try
            {
                var page = Shell.Current.CurrentPage as MainPage;
                if (page != null)
                {
                    page.ShellStopTracking();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Flyout StopTracking failed: {ex}");
            }
        }

        private async void OnFlyoutTestDatabaseClicked(object sender, EventArgs e)
        {
            try
            {
                var page = Shell.Current.CurrentPage as MainPage;
                if (page != null)
                {
                    page.ShellTestDatabase();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Flyout TestDatabase failed: {ex}");
            }
        }

        private async void OnFlyoutClearDatabaseClicked(object sender, EventArgs e)
        {
            try
            {
                var page = Shell.Current.CurrentPage as MainPage;
                if (page != null)
                {
                    page.ShellClearDatabase();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Flyout ClearDatabase failed: {ex}");
            }
        }

        private async void OnFlyoutSimulateWalkClicked(object sender, EventArgs e)
        {
            try
            {
                var page = Shell.Current.CurrentPage as MainPage;
                if (page != null)
                {
                    page.ShellSimulateWalk();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Flyout SimulateWalk failed: {ex}");
            }
        }
    }
}
