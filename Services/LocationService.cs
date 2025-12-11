using LocationTracker.Models;
using Microsoft.Extensions.Logging;
using System.Timers;

namespace LocationTracker.Services
{
    /// <summary>
    /// Crash-proof location tracking service
    /// Continuously tracks location and saves to database
    /// </summary>
    public class LocationService : IDisposable
    {
        private readonly ILogger<LocationService>? _logger;
        private readonly DatabaseService _databaseService;
        private System.Timers.Timer? _trackingTimer;
        private bool _isTracking = false;
        private bool _disposed = false;
        private readonly SemaphoreSlim _trackingLock = new(1, 1);

        // Tracking configuration
        private readonly TimeSpan _trackingInterval = TimeSpan.FromSeconds(5); // Track every 5 seconds
        private readonly GeolocationAccuracy _desiredAccuracy = GeolocationAccuracy.Best;

        // Statistics
        public int PointsTracked { get; private set; } = 0;
        public DateTime? LastTrackingTime { get; private set; }
        public LocationPoint? LastLocation { get; private set; }

        // Events
        public event EventHandler<LocationPoint>? LocationUpdated;
        public event EventHandler<string>? TrackingError;
        public event EventHandler? TrackingStarted;
        public event EventHandler? TrackingStopped;

        public bool IsTracking => _isTracking;

        public LocationService(DatabaseService databaseService, ILogger<LocationService>? logger = null)
        {
            _databaseService = databaseService ?? throw new ArgumentNullException(nameof(databaseService));
            _logger = logger;
            _logger?.LogInformation("LocationService created");
        }

        /// <summary>
        /// Simulate a location update and process it as if the device reported it.
        /// This method will save the point to the database and raise the LocationUpdated event.
        /// </summary>
        public async Task SimulateLocationAsync(LocationPoint locationPoint)
        {
            await _trackingLock.WaitAsync();
            try
            {
                // Save to DB
                await _databaseService.AddLocationPointAsync(locationPoint);

                // Update statistics
                PointsTracked++;
                LastTrackingTime = DateTime.UtcNow;
                LastLocation = locationPoint;

                _logger?.LogInformation($"Simulated location added: {locationPoint.Latitude}, {locationPoint.Longitude}");

                // Emit event to listeners
                LocationUpdated?.Invoke(this, locationPoint);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error simulating location");
                throw;
            }
            finally
            {
                _trackingLock.Release();
            }
        }

        /// <summary>
        /// Start continuous location tracking
        /// </summary>
        public async Task StartTrackingAsync()
        {
            await _trackingLock.WaitAsync();
            try
            {
                if (_isTracking)
                {
                    _logger?.LogWarning("Tracking already started, ignoring request");
                    return;
                }

                _logger?.LogInformation("Starting location tracking...");

                // Ensure database is initialized
                await _databaseService.InitializeAsync();

                // Create and start timer
                _trackingTimer = new System.Timers.Timer(_trackingInterval.TotalMilliseconds);
                _trackingTimer.Elapsed += OnTrackingTimerElapsed;
                _trackingTimer.AutoReset = true;
                _trackingTimer.Start();

                _isTracking = true;
                PointsTracked = 0;

                _logger?.LogInformation($"Location tracking started. Interval: {_trackingInterval.TotalSeconds} seconds");
                TrackingStarted?.Invoke(this, EventArgs.Empty);

                // Get first location immediately
                await TrackLocationAsync();
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error starting location tracking");
                _isTracking = false;
                throw;
            }
            finally
            {
                _trackingLock.Release();
            }
        }

        /// <summary>
        /// Stop location tracking
        /// </summary>
        public async Task StopTrackingAsync()
        {
            await _trackingLock.WaitAsync();
            try
            {
                if (!_isTracking)
                {
                    _logger?.LogWarning("Tracking not started, ignoring stop request");
                    return;
                }

                _logger?.LogInformation("Stopping location tracking...");

                if (_trackingTimer != null)
                {
                    _trackingTimer.Stop();
                    _trackingTimer.Elapsed -= OnTrackingTimerElapsed;
                    _trackingTimer.Dispose();
                    _trackingTimer = null;
                }

                _isTracking = false;

                _logger?.LogInformation($"Location tracking stopped. Total points tracked: {PointsTracked}");
                TrackingStopped?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error stopping location tracking");
                throw;
            }
            finally
            {
                _trackingLock.Release();
            }
        }

        /// <summary>
        /// Timer callback - tracks location on each interval
        /// </summary>
        private async void OnTrackingTimerElapsed(object? sender, ElapsedEventArgs e)
        {
            try
            {
                await TrackLocationAsync();
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error in tracking timer callback");
                // Don't rethrow - keep tracking
            }
        }

        /// <summary>
        /// Get current location and save to database
        /// </summary>
        private async Task TrackLocationAsync()
        {
            try
            {
                _logger?.LogDebug("Getting current location...");

                // Check if location services are available
                var request = new GeolocationRequest(_desiredAccuracy, TimeSpan.FromSeconds(10));

                // Get location with timeout
                var location = await Geolocation.Default.GetLocationAsync(request);

                if (location == null)
                {
                    _logger?.LogWarning("Failed to get location - returned null");
                    TrackingError?.Invoke(this, "Failed to get location");
                    return;
                }

                _logger?.LogDebug($"Location obtained: {location.Latitude}, {location.Longitude}");

                // Create location point
                var locationPoint = new LocationPoint
                {
                    Latitude = location.Latitude,
                    Longitude = location.Longitude,
                    Altitude = location.Altitude,
                    Accuracy = location.Accuracy,
                    Timestamp = location.Timestamp.UtcDateTime,
                    Speed = location.Speed,
                    Heading = location.Course,
                    IsValid = true
                };

                // Save to database
                await _databaseService.AddLocationPointAsync(locationPoint);

                // Update statistics
                PointsTracked++;
                LastTrackingTime = DateTime.UtcNow;
                LastLocation = locationPoint;

                _logger?.LogInformation($"Location tracked and saved: {locationPoint.Latitude:F6}, {locationPoint.Longitude:F6} (Total: {PointsTracked})");

                // Notify listeners
                LocationUpdated?.Invoke(this, locationPoint);
            }
            catch (FeatureNotSupportedException ex)
            {
                _logger?.LogError(ex, "Location services not supported on this device");
                TrackingError?.Invoke(this, "Location services not supported");
            }
            catch (FeatureNotEnabledException ex)
            {
                _logger?.LogError(ex, "Location services not enabled");
                TrackingError?.Invoke(this, "Location services not enabled");
            }
            catch (PermissionException ex)
            {
                _logger?.LogError(ex, "Location permission not granted");
                TrackingError?.Invoke(this, "Location permission required");

                // Stop tracking if permission denied
                await StopTrackingAsync();
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Unexpected error tracking location");
                TrackingError?.Invoke(this, $"Error: {ex.Message}");
            }
        }

        /// <summary>
        /// Get a single location point without starting continuous tracking
        /// </summary>
        public async Task<LocationPoint?> GetCurrentLocationAsync()
        {
            try
            {
                _logger?.LogInformation("Getting single location...");

                var request = new GeolocationRequest(_desiredAccuracy, TimeSpan.FromSeconds(10));
                var location = await Geolocation.Default.GetLocationAsync(request);

                if (location == null)
                {
                    _logger?.LogWarning("Failed to get single location");
                    return null;
                }

                var locationPoint = new LocationPoint
                {
                    Latitude = location.Latitude,
                    Longitude = location.Longitude,
                    Altitude = location.Altitude,
                    Accuracy = location.Accuracy,
                    Timestamp = location.Timestamp.UtcDateTime,
                    Speed = location.Speed,
                    Heading = location.Course,
                    IsValid = true
                };

                _logger?.LogInformation($"Single location obtained: {locationPoint.Latitude:F6}, {locationPoint.Longitude:F6}");
                return locationPoint;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error getting single location");
                return null;
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            try
            {
                _logger?.LogInformation("Disposing LocationService");
                StopTrackingAsync().Wait(TimeSpan.FromSeconds(5));
                _trackingLock?.Dispose();
                _disposed = true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error disposing LocationService");
            }
        }
    }
}
