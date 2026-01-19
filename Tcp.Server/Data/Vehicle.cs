using System.Text.Json;
//using NetTopologySuite.Geometries;


namespace Tcp.Server.Data
{
    public class Vehicle
    {
        public Guid Id { get; set; }

        // IMEI or tracker ID – unique
        public string DeviceId { get; set; } = default!;

        public string PlateNumber { get; set; } = default!;
        public string? Model { get; set; }

        public Guid? GroupId { get; set; }

        public int? Year { get; set; }
        public string? FuelType { get; set; }

        // metadata jsonb – several mapping options; here use JsonDocument
        public JsonDocument? Metadata { get; set; }  // maps to jsonb [web:155][web:158]

        public ICollection<VehiclePosition> Positions { get; set; } = new List<VehiclePosition>();
        public ICollection<Trip> Trips { get; set; } = new List<Trip>();
        public VehicleLastPosition? LastPosition { get; set; }          // 1:1
        public ICollection<Stop> Stops { get; set; } = new List<Stop>();
        public ICollection<Event> Events { get; set; } = new List<Event>();
    }

}
