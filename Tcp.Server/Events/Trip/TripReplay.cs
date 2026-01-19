namespace Tcp.Server.Events.Trip
{
    public class TripReplay
    {
        public Guid Id { get; set; }                  // TripId
        public Guid VehicleId { get; set; }
        public DateTimeOffset StartedAt { get; set; }
        public DateTimeOffset? EndedAt { get; set; }

        public List<TripReplayPoint> Points { get; set; } = new();
        public List<TripReplayStop> Stops { get; set; } = new();
        public List<TripReplayOverspeed> Overspeeds { get; set; } = new();
    }

    public record TripReplayPoint(
        DateTimeOffset At,
        double Latitude,
        double Longitude,
        double Speed);

    public record TripReplayStop(
        DateTimeOffset StartedAt,
        DateTimeOffset? EndedAt,
        double Latitude,
        double Longitude);

    public record TripReplayOverspeed(
        DateTimeOffset At,
        double Latitude,
        double Longitude,
        double Speed,
        double Limit);

}
