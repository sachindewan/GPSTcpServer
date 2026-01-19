namespace Tcp.Server.Events.Trip
{
    public class Trip
    {
        public Guid Id { get; private set; }
        public Guid VehicleId { get; private set; }
        public DateTimeOffset StartedAt { get; private set; }
        public DateTimeOffset? EndedAt { get; private set; }
        public bool IsActive => EndedAt == null;

        public double StartLat { get; private set; }
        public double StartLon { get; private set; }
        public double? EndLat { get; private set; }
        public double? EndLon { get; private set; }

        public int LocationCount { get; private set; }
        public int StopsCount { get; private set; }
        public int OverspeedCount { get; private set; }

        public static Trip Create(TripStarted e)
        {
            return new Trip
            {
                Id = e.TripId,
                VehicleId = e.VehicleId,
                StartedAt = e.StartedAt,
                StartLat = e.StartLat,
                StartLon = e.StartLon
            };
        }

        public Trip Apply(TripLocationRecorded e)
        {
            LocationCount++;
            return this;
        }

        public Trip Apply(StopDetected e)
        {
            StopsCount++;
            return this;
        }

        public Trip Apply(OverspeedDetected e)
        {
            OverspeedCount++;
            return this;
        }

        public Trip Apply(TripEnded e)
        {
            EndedAt = e.EndedAt;
            EndLat = e.EndLat;
            EndLon = e.EndLon;
            return this;
        }
    }

    public record TripStarted(
    Guid TripId,
    Guid VehicleId,
    DateTimeOffset StartedAt,
    double StartLat,
    double StartLon);

    public record TripLocationRecorded(
        Guid TripId,
        DateTimeOffset At,
        double Latitude,
        double Longitude,
        double Speed);

    public record StopDetected(
        Guid TripId,
        DateTimeOffset StartedAt,
        DateTimeOffset? EndedAt,
        double Latitude,
        double Longitude);

    public record OverspeedDetected(
        Guid TripId,
        DateTimeOffset At,
        double Latitude,
        double Longitude,
        double Speed,
        double Limit);

    public record TripEnded(
        Guid TripId,
        DateTimeOffset EndedAt,
        double EndLat,
        double EndLon);

}
