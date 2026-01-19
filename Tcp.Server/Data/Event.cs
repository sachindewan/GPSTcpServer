//using NetTopologySuite.Geometries;
//using NetTopologySuite.Geometries;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;

namespace Tcp.Server.Data
{

    public class Event
    {
        public Guid Id { get; set; }

        public Guid VehicleId { get; set; }
        public Vehicle Vehicle { get; set; } = default!;

        public DateTime EventTime { get; set; }

        // e.g., "speeding", "geofence_enter", "geofence_exit", "sos", "idle_long"
        public string Type { get; set; } = default!;

        public string? Severity { get; set; }   // e.g., "info", "warning", "critical"

        // Optional location for the event
        //[Column(TypeName = "geometry (Point, 4326)")]
        //public Point? Pos { get; set; }

        // Extra fields (speed limit, geofence id, etc.) in jsonb
        public JsonDocument? Data { get; set; }
    }

}
