//using NetTopologySuite.Geometries;


namespace Tcp.Server.Data
{
    public class Trip
    {
        public Guid Id { get; set; }

        public Guid VehicleId { get; set; }
        public Vehicle Vehicle { get; set; } = default!;

        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }

        //public Point StartPos { get; set; } = default!;
        //public Point EndPos { get; set; } = default!;

        public double TotalDistanceM { get; set; }
        public int DrivingTimeS { get; set; }
        public int IdleTimeS { get; set; }

        public int StopsCount { get; set; }
    }

}
