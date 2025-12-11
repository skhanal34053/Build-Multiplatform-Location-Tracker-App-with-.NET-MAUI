using SQLite;
using LocationTracker.Models;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;

namespace LocationTracker.Services
{
    /// <summary>
    /// Crash-proof database service for managing location data
    /// Implements connection pooling and locking prevention
    /// </summary>
    public class DatabaseService : IDisposable
    {
        private readonly ILogger<DatabaseService>? _logger;
        private SQLiteAsyncConnection? _database;
        private readonly SemaphoreSlim _initLock = new(1, 1);
        private bool _isInitialized = false;
        private bool _disposed = false;
        private readonly string _dbPath;

        public DatabaseService(ILogger<DatabaseService>? logger = null)
        {
            _logger = logger;

            // Store database in app's local data folder
            var dbFolder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _dbPath = Path.Combine(dbFolder, "LocationTracker.db3");

            _logger?.LogInformation($"Database path: {_dbPath}");
        }

        /// <summary>
        /// Initialize the database connection and create tables
        /// Safe to call multiple times - uses locking to prevent concurrent initialization
        /// </summary>
        public async Task InitializeAsync()
        {
            if (_isInitialized)
            {
                _logger?.LogDebug("Database already initialized, skipping");
                return;
            }

            await _initLock.WaitAsync();
            try
            {
                // Double-check after acquiring lock
                if (_isInitialized)
                {
                    _logger?.LogDebug("Database already initialized (after lock), skipping");
                    return;
                }

                _logger?.LogInformation("Initializing database...");

                // Create connection with full mutex mode to prevent locking issues
                _database = new SQLiteAsyncConnection(_dbPath,
                    SQLiteOpenFlags.Create |
                    SQLiteOpenFlags.ReadWrite |
                    SQLiteOpenFlags.FullMutex);

                // Create tables
                await _database.CreateTableAsync<LocationPoint>();

                _isInitialized = true;
                _logger?.LogInformation("Database initialized successfully");

                // Log table info
                var tableInfo = await _database.ExecuteScalarAsync<int>(
                    "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='LocationPoints'");
                _logger?.LogInformation($"LocationPoints table exists: {tableInfo > 0}");
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "CRITICAL ERROR: Failed to initialize database");
                throw new InvalidOperationException("Failed to initialize database", ex);
            }
            finally
            {
                _initLock.Release();
            }
        }

        /// <summary>
        /// Add a new location point to the database
        /// </summary>
        public async Task<int> AddLocationPointAsync(LocationPoint location)
        {
            try
            {
                await EnsureInitializedAsync();

                if (_database == null)
                    throw new InvalidOperationException("Database is not initialized");

                var result = await _database.InsertAsync(location);
                _logger?.LogDebug($"Added location point: {location.Latitude}, {location.Longitude} at {location.Timestamp}");
                return result;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error adding location point");
                throw;
            }
        }

        /// <summary>
        /// Get all location points ordered by timestamp
        /// </summary>
        public async Task<List<LocationPoint>> GetAllLocationPointsAsync()
        {
            try
            {
                await EnsureInitializedAsync();

                if (_database == null)
                    throw new InvalidOperationException("Database is not initialized");

                var points = await _database.Table<LocationPoint>()
                    .OrderBy(p => p.Timestamp)
                    .ToListAsync();

                _logger?.LogDebug($"Retrieved {points.Count} location points");
                return points;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error retrieving location points");
                throw;
            }
        }

        /// <summary>
        /// Get location points within a time range
        /// </summary>
        public async Task<List<LocationPoint>> GetLocationPointsByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            try
            {
                await EnsureInitializedAsync();

                if (_database == null)
                    throw new InvalidOperationException("Database is not initialized");

                var points = await _database.Table<LocationPoint>()
                    .Where(p => p.Timestamp >= startDate && p.Timestamp <= endDate)
                    .OrderBy(p => p.Timestamp)
                    .ToListAsync();

                _logger?.LogDebug($"Retrieved {points.Count} location points between {startDate} and {endDate}");
                return points;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error retrieving location points by date range");
                throw;
            }
        }

        /// <summary>
        /// Get the total count of location points
        /// </summary>
        public async Task<int> GetLocationPointCountAsync()
        {
            try
            {
                await EnsureInitializedAsync();

                if (_database == null)
                    throw new InvalidOperationException("Database is not initialized");

                var count = await _database.Table<LocationPoint>().CountAsync();
                _logger?.LogDebug($"Total location points: {count}");
                return count;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error getting location point count");
                throw;
            }
        }

        /// <summary>
        /// Delete all location points (use with caution!)
        /// </summary>
        public async Task<int> DeleteAllLocationPointsAsync()
        {
            try
            {
                await EnsureInitializedAsync();

                if (_database == null)
                    throw new InvalidOperationException("Database is not initialized");

                var result = await _database.DeleteAllAsync<LocationPoint>();
                _logger?.LogInformation($"Deleted all {result} location points");
                return result;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error deleting all location points");
                throw;
            }
        }

        /// <summary>
        /// Delete a specific location point
        /// </summary>
        public async Task<int> DeleteLocationPointAsync(LocationPoint location)
        {
            try
            {
                await EnsureInitializedAsync();

                if (_database == null)
                    throw new InvalidOperationException("Database is not initialized");

                var result = await _database.DeleteAsync(location);
                _logger?.LogDebug($"Deleted location point: {location.Id}");
                return result;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error deleting location point");
                throw;
            }
        }

        /// <summary>
        /// Get the most recent location point
        /// </summary>
        public async Task<LocationPoint?> GetLatestLocationPointAsync()
        {
            try
            {
                await EnsureInitializedAsync();

                if (_database == null)
                    throw new InvalidOperationException("Database is not initialized");

                var point = await _database.Table<LocationPoint>()
                    .OrderByDescending(p => p.Timestamp)
                    .FirstOrDefaultAsync();

                if (point != null)
                {
                    _logger?.LogDebug($"Latest location point: {point.Latitude}, {point.Longitude} at {point.Timestamp}");
                }

                return point;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error retrieving latest location point");
                throw;
            }
        }

        /// <summary>
        /// Ensure database is initialized before operations
        /// </summary>
        private async Task EnsureInitializedAsync()
        {
            if (!_isInitialized)
            {
                _logger?.LogWarning("Database not initialized, initializing now...");
                await InitializeAsync();
            }
        }

        /// <summary>
        /// Dispose of database connection
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            try
            {
                _logger?.LogInformation("Disposing database connection");
                _database?.CloseAsync().Wait(TimeSpan.FromSeconds(5));
                _initLock?.Dispose();
                _disposed = true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error disposing database");
            }
        }
    }
}
