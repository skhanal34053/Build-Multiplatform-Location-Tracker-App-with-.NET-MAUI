using Microsoft.Extensions.Logging;
using LocationTracker.Services;
using LocationTracker.Models;
using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Devices.Sensors; // Added for Location struct
using MapControl = Microsoft.Maui.Controls.Maps.Map;

#if !WINDOWS
using Microsoft.Maui.Maps;
using MapSpanControl = Microsoft.Maui.Maps.MapSpan;
#endif

namespace LocationTracker
{
    public partial class MainPage : ContentPage
    {
#if !WINDOWS
        private MapControl? _map;
#endif
        private WebView? _windowsWebView;
        private readonly ILogger<MainPage>? _logger;
        private readonly DatabaseService _databaseService;
        private readonly LocationService _locationService;
        private bool _isInitialized = false;

        public MainPage(ILogger<MainPage>? logger = null, DatabaseService? databaseService = null, LocationService? locationService = null)
        {
            try
            {
                LocationTracker.Utilities.StartupLogger.Append("MainPage: constructor start");
                _logger = logger;
                _databaseService = databaseService ?? throw new ArgumentNullException(nameof(databaseService), "DatabaseService cannot be null");
                _locationService = locationService ?? throw new ArgumentNullException(nameof(locationService), "LocationService cannot be null");

                _logger?.LogInformation("MainPage constructor called");

                InitializeComponent();

                // Subscribe to location service events
                _locationService.LocationUpdated += OnLocationUpdated;
                _locationService.TrackingError += OnTrackingError;
                _locationService.TrackingStarted += OnTrackingStarted;
                _locationService.TrackingStopped += OnTrackingStopped;

                _logger?.LogInformation("MainPage InitializeComponent completed");
                LocationTracker.Utilities.StartupLogger.Append("MainPage: InitializeComponent completed");
                SimulateWalkButton.IsVisible = !OperatingSystem.IsWindows();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"CRITICAL ERROR in MainPage constructor: {ex}");
                _logger?.LogError(ex, "Failed to initialize MainPage");
                throw;
            }
        }

        public bool IsTracking => _locationService?.IsTracking ?? false;

        // Called by AppShell to start simulation
        public void ShellSimulateWalk() => _ = SimulateWalkAndTrackAsync();

        protected override async void OnAppearing()
        {
            try
            {
                base.OnAppearing();
                _logger?.LogInformation("MainPage OnAppearing called");

                // Prevent re-initialization on subsequent appearances
                if (_isInitialized)
                {
                    _logger?.LogInformation("MainPage already initialized, skipping permission check");
                    return;
                }

                await CheckAndRequestPermissions();
                await InitializeDatabaseAsync();
                await InitializeMapAsync();
                _isInitialized = true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error in OnAppearing");
                System.Diagnostics.Debug.WriteLine($"ERROR in OnAppearing: {ex}");
                StatusLabel.Text = "Error during initialization";
                PermissionStatusLabel.Text = ex.Message;
            }
        }

        private async Task CheckAndRequestPermissions()
        {
            try
            {
                _logger?.LogInformation("Starting permission check");
                StatusLabel.Text = "Checking Permissions...";

                // Check Location When In Use
                var locationStatus = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
                _logger?.LogInformation($"LocationWhenInUse permission status: {locationStatus}");

                if (locationStatus != PermissionStatus.Granted)
                {
                    _logger?.LogInformation("Location permission not granted, showing request button");
                    PermissionStatusLabel.Text = $"Location Permission: {locationStatus}";
                    RequestPermissionsButton.IsVisible = true;
                    StatusLabel.Text = "Permissions Required";
                }
                else
                {
                    _logger?.LogInformation("All permissions granted");
                    PermissionStatusLabel.Text = "Location Permission: Granted ✓";
                    StatusLabel.Text = "Ready - All Permissions Granted";
                    RequestPermissionsButton.IsVisible = false;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error checking permissions");
                System.Diagnostics.Debug.WriteLine($"ERROR in CheckAndRequestPermissions: {ex}");
                StatusLabel.Text = "Error checking permissions";
                PermissionStatusLabel.Text = ex.Message;
                throw;
            }
        }

        private async void OnRequestPermissionsClicked(object? sender, EventArgs e)
        {
            try
            {
                _logger?.LogInformation("User clicked Request Permissions button");
                StatusLabel.Text = "Requesting Permissions...";
                RequestPermissionsButton.IsEnabled = false;

                // Request Location When In Use
                var locationStatus = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
                _logger?.LogInformation($"Location permission request result: {locationStatus}");

                if (locationStatus == PermissionStatus.Granted)
                {
                    PermissionStatusLabel.Text = "Location Permission: Granted ✓";
                    StatusLabel.Text = "Ready - All Permissions Granted";
                    RequestPermissionsButton.IsVisible = false;
                }
                else
                {
                    PermissionStatusLabel.Text = $"Location Permission: {locationStatus}";
                    StatusLabel.Text = "Permissions Denied or Restricted";

                    // Show alert to user
                    await DisplayAlert("Permissions Required",
                        "This app requires location permission to track your location. Please grant permission in Settings.",
                        "OK");
                }

                RequestPermissionsButton.IsEnabled = true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error requesting permissions");
                System.Diagnostics.Debug.WriteLine($"ERROR in OnRequestPermissionsClicked: {ex}");

                StatusLabel.Text = "Error requesting permissions";
                PermissionStatusLabel.Text = ex.Message;
                RequestPermissionsButton.IsEnabled = true;

                await DisplayAlert("Error", $"Failed to request permissions: {ex.Message}", "OK");
            }
        }

        private async Task InitializeDatabaseAsync()
        {
            try
            {
                _logger?.LogInformation("Initializing database...");
                DatabaseStatusLabel.Text = "Database: Initializing...";

                await _databaseService.InitializeAsync();

                var count = await _databaseService.GetLocationPointCountAsync();
                DatabaseStatusLabel.Text = $"Database: Ready ({count} points stored)";

                _logger?.LogInformation($"Database initialized successfully. {count} points in database");
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error initializing database");
                DatabaseStatusLabel.Text = "Database: Error";
                await DisplayAlert("Database Error", $"Failed to initialize database: {ex.Message}", "OK");
            }
        }

        // ===== Phase 4: Map Methods =====

        private async Task InitializeMapAsync()
        {
            try
            {
                _logger?.LogInformation("Initializing map...");
                // Skip map initialization on Windows (we use placeholder to avoid crashes in unpackaged mode)
                if (OperatingSystem.IsWindows())
                {
                    _logger?.LogInformation("OperatingSystem.IsWindows detected — skipping Map initialization (placeholder remains)");
                    MapPlaceholderLabel.IsVisible = false;
                    _windowsWebView = WindowsMapWebView;
                    if (_windowsWebView != null)
                    {
                        _windowsWebView.IsVisible = true;
                        _windowsWebView.Source = new HtmlWebViewSource { Html = GetWindowsMapHtml() };
                        _windowsWebView.Navigated += OnWindowsMapNavigated;
                    }
                    return;
                }

#if !WINDOWS
                // Create the Map control dynamically for iOS/Android so the Windows build never loads the map
                if (_map == null)
                {
                    // Attempt to center map on last known location
                    var last = await _databaseService.GetLatestLocationPointAsync();
                    var center = last is not null
                        ? new Microsoft.Maui.Devices.Sensors.Location(last.Latitude, last.Longitude)
                        : new Microsoft.Maui.Devices.Sensors.Location(37.7749, -122.4194); // default San Francisco if unknown

                    _map = new MapControl(MapSpanControl.FromCenterAndRadius(center, Distance.FromKilometers(1)))
                    {
                        MapType = MapType.Street,
                        IsShowingUser = true,
                        HorizontalOptions = LayoutOptions.Fill,
                        VerticalOptions = LayoutOptions.Fill
                    };

                    // Add to the named container created in XAML
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        try
                        {
                            // Remove placeholder and add map
                            MapPlaceholderLabel.IsVisible = false;
                            MapContainer.Children.Add(_map);
                        }
                        catch (Exception ex)
                        {
                            _logger?.LogError(ex, "Error adding map to container");
                        }
                    });

                    // Load existing breadcrumbs into map
                    await LoadBreadcrumbsAsync();
                }

                _logger?.LogInformation("Map initialized for this platform");
#endif
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error initializing or adding Map control");
                // Fail gracefully — keep placeholder visible
                MainThread.BeginInvokeOnMainThread(() => MapPlaceholderLabel.IsVisible = true);
            }
        }

        private async Task LoadBreadcrumbsAsync()
        {
#if !WINDOWS
            try
            {
                if (_map == null)
                {
                    _logger?.LogInformation("LoadBreadcrumbsAsync: map is null — skipping map load");
                    return;
                }

                _logger?.LogInformation("Loading breadcrumbs from database into map");

                var points = await _databaseService.GetAllLocationPointsAsync();

                // Optional safeguard: limit the number of elements to avoid UI performance issues
                const int maxElements = 1000;
                var toLoad = points.TakeLast(Math.Min(points.Count, maxElements)).ToList();

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    try
                    {
                        // Clear any existing elements
                        _map.MapElements.Clear();

                        for (int i = 0; i < toLoad.Count; i++)
                        {
                            var p = toLoad[i];
                            AddBreadcrumbToMap(p, i);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger?.LogError(ex, "Error while adding breadcrumb elements to map");
                    }
                });
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error loading breadcrumbs");
            }
#else
            _logger?.LogInformation("LoadBreadcrumbsAsync: Windows build — skipping map-related work");
            await Task.CompletedTask;
            return;
#endif
        }

        private void OnWindowsMapNavigated(object? sender, WebNavigatedEventArgs e)
        {
            try
            {
                _logger?.LogInformation("Windows WebView navigated — initializing map and loading breadcrumbs");
                // Add existing breadcrumbs to the map now that JS environment is ready
                _ = LoadWindowsBreadcrumbsAsync();
                // Center map on the latest point if available
                _ = CenterWindowsMapOnLatestAsync();
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error during OnWindowsMapNavigated");
            }
        }

        private async Task LoadWindowsBreadcrumbsAsync()
        {
            try
            {
                var points = await _databaseService.GetAllLocationPointsAsync();
                const int maxElements = 1000;
                var toLoad = points.TakeLast(Math.Min(points.Count, maxElements)).ToList();

                foreach (var (p, idx) in toLoad.Select((pt, i) => (pt, i)))
                {
                    var color = (idx % 2 == 0) ? "red" : "blue";
                    var js = $"addBreadcrumb({p.Latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {p.Longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}, '{color}');";
                    await WindowsMapWebView.EvaluateJavaScriptAsync(js);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error loading initial breadcrumbs into Windows WebView");
            }
        }

        private async Task CenterWindowsMapOnLatestAsync()
        {
            try
            {
                var last = await _databaseService.GetLatestLocationPointAsync();
                if (last != null && WindowsMapWebView != null && WindowsMapWebView.IsVisible)
                {
                    var js = $"setView({last.Latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {last.Longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}, 14);";
                    await WindowsMapWebView.EvaluateJavaScriptAsync(js);
                    // Also place a current location marker
                    var js2 = $"updateCurrentLocation({last.Latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {last.Longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)});";
                    await WindowsMapWebView.EvaluateJavaScriptAsync(js2);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error centering Windows map on latest point");
            }
        }

        private async void AddBreadcrumbToMap(LocationPoint point, int index)
        {
#if !WINDOWS
            try
            {
                _logger?.LogDebug($"Adding breadcrumb to map at: {point.Latitude:F6}, {point.Longitude:F6}");

                if (_map == null)
                {
                    _logger?.LogDebug("AddBreadcrumbToMap called but _map is null — skip map overlay");
                    return;
                }

                // Explicitly use Maui.Devices.Sensors.Location to avoid ambiguity
                var location = new Microsoft.Maui.Devices.Sensors.Location(point.Latitude, point.Longitude);

                // Choose color alternating between red and blue
                var fill = (index % 2 == 0) ? Colors.Red : Colors.Blue;
                var stroke = (index % 2 == 0) ? Colors.DarkRed : Colors.DarkBlue;

                // FIX: Use Circle (not MapCircle) and Object Initializers
                var circle = new Microsoft.Maui.Controls.Maps.Circle
                {
                    Center = location,
                    Radius = Distance.FromMeters(6),
                    FillColor = fill.WithAlpha(0.9f),
                    StrokeColor = stroke,
                    StrokeWidth = 1
                };

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    try
                    {
                        _map.MapElements.Add(circle);

                        // Optionally move camera to show the newest point
                        if (index == 0 || point.Timestamp >= DateTime.UtcNow.AddMinutes(-1))
                        {
                            _map.MoveToRegion(MapSpanControl.FromCenterAndRadius(location, Distance.FromMeters(300)));
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger?.LogError(ex, "Failed to add Circle element to map");
                    }
                });
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "AddBreadcrumbToMap failed");
            }
#else
            // Windows build: add marker to WebView if available
            try
            {
                if (WindowsMapWebView != null && WindowsMapWebView.IsVisible)
                {
                    // Choose color alternating between red and blue
                    var color = (index % 2 == 0) ? "red" : "blue";
                    var js = $"addBreadcrumb({point.Latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {point.Longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}, '{color}');";
                    await WindowsMapWebView.EvaluateJavaScriptAsync(js);
                    // Also update the current location marker
                    var js2 = $"updateCurrentLocation({point.Latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {point.Longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)});";
                    await WindowsMapWebView.EvaluateJavaScriptAsync(js2);
                }
                else
                {
                    _logger?.LogDebug($"AddBreadcrumbToMap: WindowsWebView not ready; breadcrumb ({point.Latitude}, {point.Longitude}) logged to database only");
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error adding breadcrumb to Windows WebView");
            }
#endif
        }

        // Embedded Windows HTML map using Leaflet (CDN). Keep simple and self-contained.
        private string GetWindowsMapHtml()
        {
            return @"<!DOCTYPE html>
        <html>
        <head>
            <meta name='viewport' content='width=device-width, initial-scale=1.0'>
            <link rel='stylesheet' href='https://unpkg.com/leaflet@1.9.4/dist/leaflet.css'/>
            <style>html,body,#map{height:100%;width:100%;margin:0;padding:0;}#map{background:#EEE;}</style>
            <script src='https://unpkg.com/leaflet@1.9.4/dist/leaflet.js'></script>
        </head>
        <body>
            <div id='map'></div>
                <script>
                var map = L.map('map').setView([37.7749, -122.4194], 13);
                L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', { maxZoom: 19 }).addTo(map);
                var markers = [];
                var currentMarker = null;
                function addBreadcrumb(lat, lon, color) {
                    try {
                        var circle = L.circleMarker([lat, lon], { radius: 6, color: color, fillColor: color, fillOpacity: 0.9 });
                        circle.addTo(map);
                        markers.push(circle);
                        if (markers.length > 1) {
                            map.panTo([lat, lon]);
                        }
                        return true;
                    } catch (e) {
                        return false;
                    }
                }
                function clearBreadcrumbs() { markers.forEach(m => map.removeLayer(m)); markers = []; }
                function updateCurrentLocation(lat, lon) {
                    try {
                        if (currentMarker) { map.removeLayer(currentMarker); }
                        currentMarker = L.circleMarker([lat, lon], { radius: 7, color: 'green', fillColor: 'green', fillOpacity: 0.9 });
                        currentMarker.addTo(map);
                        map.panTo([lat, lon]);
                        return true;
                    } catch (e) { return false; }
                }
                function setView(lat, lon, zoom) {
                    try { map.setView([lat, lon], zoom); return true; } catch (e) { return false; }
                }
            </script>
        </body>
        </html>";
        }

        private async void OnTestDatabaseClicked(object? sender, EventArgs e)
        {
            try
            {
                _logger?.LogInformation("Testing database...");
                TestDatabaseButton.IsEnabled = false;
                DatabaseStatusLabel.Text = "Database: Testing...";

                // Create a test location point
                var testPoint = new LocationPoint
                {
                    Latitude = 47.6062 + (Random.Shared.NextDouble() - 0.5) * 0.01, // Seattle area with slight variation
                    Longitude = -122.3321 + (Random.Shared.NextDouble() - 0.5) * 0.01,
                    Altitude = 50 + Random.Shared.NextDouble() * 100,
                    Accuracy = 10 + Random.Shared.NextDouble() * 20,
                    Timestamp = DateTime.UtcNow,
                    Speed = Random.Shared.NextDouble() * 5,
                    IsValid = true
                };

                // Add to database
                await _databaseService.AddLocationPointAsync(testPoint);
                // Add to map immediately for feedback (Windows WebView or mobile map)
                AddBreadcrumbToMap(testPoint, (int)Math.Max(0, (await _databaseService.GetLocationPointCountAsync()) - 1));

                // Get updated count
                var count = await _databaseService.GetLocationPointCountAsync();

                // Get latest point to verify
                var latest = await _databaseService.GetLatestLocationPointAsync();

                DatabaseStatusLabel.Text = $"Database: Test successful! ({count} points)";

                await DisplayAlert("Database Test",
                    $"Successfully added test location point!\n\n" +
                    $"Total points in database: {count}\n" +
                    $"Latest point: {latest?.Latitude:F4}, {latest?.Longitude:F4}\n" +
                    $"Timestamp: {latest?.Timestamp:HH:mm:ss}",
                    "OK");

                _logger?.LogInformation($"Database test successful. Added point at {testPoint.Latitude}, {testPoint.Longitude}");
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error testing database");
                DatabaseStatusLabel.Text = "Database: Test failed";
                await DisplayAlert("Error", $"Database test failed: {ex.Message}", "OK");
            }
            finally
            {
                TestDatabaseButton.IsEnabled = true;
            }
        }

        private async void OnClearDatabaseClicked(object? sender, EventArgs e)
        {
            try
            {
                _logger?.LogInformation("Clearing database...");

                // Confirm with user
                bool confirm = await DisplayAlert("Confirm",
                    "Are you sure you want to delete all location points?",
                    "Yes", "No");

                if (!confirm)
                {
                    _logger?.LogInformation("Database clear cancelled by user");
                    return;
                }

                ClearDatabaseButton.IsEnabled = false;
                DatabaseStatusLabel.Text = "Database: Clearing...";

                var deleted = await _databaseService.DeleteAllLocationPointsAsync();

                // Map not available on Windows - no need to clear map elements
                try
                {
                    if (WindowsMapWebView != null && WindowsMapWebView.IsVisible)
                    {
                        await WindowsMapWebView.EvaluateJavaScriptAsync("clearBreadcrumbs();");
                    }
#if !WINDOWS
                    else if (_map != null)
                    {
                        _map.MapElements.Clear();
                    }
#endif
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Error clearing map elements");
                }

                DatabaseStatusLabel.Text = "Database: Ready (0 points stored)";

                await DisplayAlert("Database Cleared",
                    $"Successfully deleted {deleted} location points.",
                    "OK");

                _logger?.LogInformation($"Database cleared. Deleted {deleted} points");
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error clearing database");
                DatabaseStatusLabel.Text = "Database: Error";
                await DisplayAlert("Error", $"Failed to clear database: {ex.Message}", "OK");
            }
            finally
            {
                ClearDatabaseButton.IsEnabled = true;
            }
        }

        // ===== Phase 3: Location Tracking Methods =====

        private async void OnStartTrackingClicked(object? sender, EventArgs e)
        {
            try
            {
                _logger?.LogInformation("Start tracking button clicked");
                StartTrackingButton.IsEnabled = false;
                TrackingStatusLabel.Text = "Tracking: Starting...";

                await _locationService.StartTrackingAsync();

                StartTrackingButton.IsEnabled = false;
                StopTrackingButton.IsEnabled = true;

                _logger?.LogInformation("Tracking started successfully");
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error starting tracking");
                TrackingStatusLabel.Text = "Tracking: Error starting";
                StartTrackingButton.IsEnabled = true;
                await DisplayAlert("Error", $"Failed to start tracking: {ex.Message}", "OK");
            }
        }

        private async void OnStopTrackingClicked(object? sender, EventArgs e)
        {
            try
            {
                _logger?.LogInformation("Stop tracking button clicked");
                StopTrackingButton.IsEnabled = false;
                TrackingStatusLabel.Text = "Tracking: Stopping...";

                await _locationService.StopTrackingAsync();

                StartTrackingButton.IsEnabled = true;
                StopTrackingButton.IsEnabled = false;

                _logger?.LogInformation("Tracking stopped successfully");
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error stopping tracking");
                TrackingStatusLabel.Text = "Tracking: Error stopping";
                StopTrackingButton.IsEnabled = true;
                await DisplayAlert("Error", $"Failed to stop tracking: {ex.Message}", "OK");
            }
        }

        private async void OnSimulateWalkClicked(object? sender, EventArgs e)
        {
            try
            {
                SimulateWalkButton.IsEnabled = false;
                await SimulateWalkAndTrackAsync();
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error in simulation click handler");
            }
            finally
            {
                SimulateWalkButton.IsEnabled = true;
            }
        }

        private async Task SimulateWalkAndTrackAsync()
        {
            try
            {
                _logger?.LogInformation("Starting simulated walk...");
                TrackingStatusLabel.Text = "Simulating walk...";

                // Determine start point - prefer the device's current live location
                var current = await _locationService.GetCurrentLocationAsync();
                LocationPoint? last = null;

                double startLat, startLon;
                if (current != null)
                {
                    startLat = current.Latitude;
                    startLon = current.Longitude;
                    _logger?.LogInformation($"Using current location as simulation start: {startLat}, {startLon}");
                }
                else
                {
                    last = await _databaseService.GetLatestLocationPointAsync();
                    startLat = last?.Latitude ?? 47.6062;
                    startLon = last?.Longitude ?? -122.3321;
                    _logger?.LogWarning("Unable to obtain current location; falling back to last DB point or default");
                }

                const double totalDistanceMeters = 3218.688; // two miles in meters
                const int steps = 50;
                var stepMeters = totalDistanceMeters / (steps - 1);
                var bearingDeg = 90.0; // East

                for (int i = 0; i < steps; i++)
                {
                    var dest = ComputeDestinationPoint(startLat, startLon, stepMeters * i, bearingDeg);
                    var point = new LocationPoint
                    {
                        Latitude = dest.lat,
                        Longitude = dest.lon,
                        Altitude = last?.Altitude ?? 0,
                        Accuracy = 5,
                        Timestamp = DateTime.UtcNow.AddSeconds(i * 1),
                        Speed = 1.5,
                        IsValid = true
                    };

                    // Use LocationService simulation API to add and propagate the point
                    await _locationService.SimulateLocationAsync(point);
                    await Task.Delay(200); // animate at 200ms interval
                }

                TrackingStatusLabel.Text = $"Simulated walk complete ({steps} points)";
                var count = await _databaseService.GetLocationPointCountAsync();
                DatabaseStatusLabel.Text = $"Database: Ready ({count} points stored)";
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error during simulation");
                TrackingStatusLabel.Text = "Simulation failed";
            }
        }

        // Compute destination point given a start in degrees, distance in meters and bearing in degrees
        private (double lat, double lon) ComputeDestinationPoint(double latDeg, double lonDeg, double distanceMeters, double bearingDeg)
        {
            const double EarthRadius = 6371000.0; // meters
            var latRad = DegreesToRadians(latDeg);
            var lonRad = DegreesToRadians(lonDeg);
            var bearingRad = DegreesToRadians(bearingDeg);
            var dR = distanceMeters / EarthRadius;

            var lat2 = Math.Asin(Math.Sin(latRad) * Math.Cos(dR) + Math.Cos(latRad) * Math.Sin(dR) * Math.Cos(bearingRad));
            var lon2 = lonRad + Math.Atan2(Math.Sin(bearingRad) * Math.Sin(dR) * Math.Cos(latRad), Math.Cos(dR) - Math.Sin(latRad) * Math.Sin(lat2));

            return (RadiansToDegrees(lat2), RadiansToDegrees(lon2));
        }

        private double DegreesToRadians(double deg) => deg * Math.PI / 180.0;
        private double RadiansToDegrees(double rad) => rad * 180.0 / Math.PI;

        // ===== Location Service Event Handlers =====

        private void OnLocationUpdated(object? sender, LocationPoint location)
        {
            try
            {
                // Update UI on main thread
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    var pointsTracked = _locationService.PointsTracked;
                    TrackingStatusLabel.Text = $"Tracking: Active ({pointsTracked} points)";

                    // Add breadcrumb to map in real-time
                    AddBreadcrumbToMap(location, pointsTracked - 1);

                    // Update database status too
                    MainThread.BeginInvokeOnMainThread(async () =>
                    {
                        try
                        {
                            var count = await _databaseService.GetLocationPointCountAsync();
                            DatabaseStatusLabel.Text = $"Database: Ready ({count} points stored)";
                        }
                        catch (Exception ex)
                        {
                            _logger?.LogError(ex, "Error updating database count");
                        }
                    });

                    _logger?.LogDebug($"Location updated: {location.Latitude:F6}, {location.Longitude:F6}");
                });
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error in OnLocationUpdated");
            }
        }

        private void OnTrackingError(object? sender, string error)
        {
            try
            {
                _logger?.LogError($"Tracking error: {error}");

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    TrackingStatusLabel.Text = $"Tracking: Error - {error}";
                });
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error in OnTrackingError");
            }
        }

        private void OnTrackingStarted(object? sender, EventArgs e)
        {
            try
            {
                _logger?.LogInformation("Tracking started event received");

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    TrackingStatusLabel.Text = "Tracking: Active (0 points)";
                    StartTrackingButton.IsEnabled = false;
                    StopTrackingButton.IsEnabled = true;
                });
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error in OnTrackingStarted");
            }
        }

        private void OnTrackingStopped(object? sender, EventArgs e)
        {
            try
            {
                var pointsTracked = _locationService.PointsTracked;
                _logger?.LogInformation($"Tracking stopped event received. Total points: {pointsTracked}");

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    TrackingStatusLabel.Text = $"Tracking: Stopped ({pointsTracked} points tracked)";
                    StartTrackingButton.IsEnabled = true;
                    StopTrackingButton.IsEnabled = false;
                });
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error in OnTrackingStopped");
            }
        }

        // Public wrappers for AppShell to call
        public void ShellStartTracking() => OnStartTrackingClicked(this, EventArgs.Empty);
        public void ShellStopTracking() => OnStopTrackingClicked(this, EventArgs.Empty);
        public void ShellTestDatabase() => OnTestDatabaseClicked(this, EventArgs.Empty);
        public void ShellClearDatabase() => OnClearDatabaseClicked(this, EventArgs.Empty);

        // Debug only: trigger an unhandled exception on a background thread
        private void OnCrashTestClicked(object? sender, EventArgs e)
        {
            try
            {
                _logger?.LogWarning("User triggered crash test: Starting background thread that throws exception");
                // Fire and forget a new thread that throws an exception that should be caught by AppDomain handler
                var t = new System.Threading.Thread(() =>
                {
                    throw new InvalidOperationException("Test unhandled exception from background thread");
                });
                t.IsBackground = true;
                t.Start();
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "CrashTestClicked handler failed to start test thread");
            }
        }
    }
}