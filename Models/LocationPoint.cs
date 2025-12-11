using SQLite;

namespace LocationTracker.Models
{
    /// <summary>
    /// Represents a single location point tracked by the app
    /// </summary>
    [Table("LocationPoints")]
    public class LocationPoint
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        /// <summary>
        /// Latitude in decimal degrees
        /// </summary>
        [Indexed]
        public double Latitude { get; set; }

        /// <summary>
        /// Longitude in decimal degrees
        /// </summary>
        [Indexed]
        public double Longitude { get; set; }

        /// <summary>
        /// Altitude in meters (if available)
        /// </summary>
        public double? Altitude { get; set; }

        /// <summary>
        /// Accuracy of the location in meters
        /// </summary>
        public double? Accuracy { get; set; }

        /// <summary>
        /// Timestamp when the location was captured (UTC)
        /// </summary>
        [Indexed]
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// Speed in meters per second (if available)
        /// </summary>
        public double? Speed { get; set; }

        /// <summary>
        /// Heading/bearing in degrees (if available)
        /// </summary>
        public double? Heading { get; set; }

        /// <summary>
        /// Whether this point was captured successfully
        /// </summary>
        public bool IsValid { get; set; } = true;

        public LocationPoint()
        {
            Timestamp = DateTime.UtcNow;
        }
    }
}
