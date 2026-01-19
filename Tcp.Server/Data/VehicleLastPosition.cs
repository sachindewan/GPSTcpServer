
//using NetTopologySuite.Geometries;

namespace Tcp.Server.Data
{
    public class VehicleLastPosition
    {
        // PK and FK to Vehicle
        public Guid Id { get; set; }
       // public Vehicle Vehicle { get; set; } = default!;

        public DateTime Time { get; set; }

        public double Lat { get; set; }
        public double Lon { get; set; }

        public double Speed { get; set; }
        public bool IgnitionOn { get; set; }

        //public Point Pos { get; set; } = default!;

        // e.g., "moving", "idle", "stopped", "offline"
        public string Status { get; set; } = default!;
    }

}
