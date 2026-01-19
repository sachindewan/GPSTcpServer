//using NetTopologySuite.Geometries;
//using NetTopologySuite.Geometries;
using System.ComponentModel.DataAnnotations.Schema;

namespace Tcp.Server.Data
{
    public class Stop
    {
        public Guid Id { get; set; }

        public Guid VehicleId { get; set; }
        public Vehicle Vehicle { get; set; } = default!;

        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }

        //[Column(TypeName = "geometry (Point, 4326)")]
        //public Point Pos { get; set; } = default!;

        public double Lat { get; set; }
        public double Lon { get; set; }

        public int DurationS { get; set; }

        // Optional reverse-geocoded address
        public string? Address { get; set; }
    }

}
