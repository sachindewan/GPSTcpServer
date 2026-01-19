
using JasperFx.Events;
using Marten;
using Marten.Events;
using Marten.Events.Aggregation;
namespace Tcp.Server.Events.Trip
{


    public class TripReplayProjection : SingleStreamProjection<TripReplay,Guid>
    {
        public TripReplay Create(IEvent<TripStarted> e)
        {
            return new TripReplay
            {
                Id = e.StreamId,
                VehicleId = e.Data.VehicleId,
                StartedAt = e.Data.StartedAt,
            };
        }

        public void Apply(IEvent<TripLocationRecorded> e, TripReplay replay)
        {
            replay.Points.Add(new TripReplayPoint(
                e.Data.At,
                e.Data.Latitude,
                e.Data.Longitude,
                e.Data.Speed));
        }

        public void Apply(IEvent<StopDetected> e, TripReplay replay)
        {
            replay.Stops.Add(new TripReplayStop(
                e.Data.StartedAt,
                e.Data.EndedAt,
                e.Data.Latitude,
                e.Data.Longitude));
        }

        public void Apply(IEvent<OverspeedDetected> e, TripReplay replay)
        {
            replay.Overspeeds.Add(new TripReplayOverspeed(
                e.Data.At,
                e.Data.Latitude,
                e.Data.Longitude,
                e.Data.Speed,
                e.Data.Limit));
        }

        public void Apply(IEvent<TripEnded> e, TripReplay replay)
        {
            replay.EndedAt = e.Data.EndedAt;
        }
    }

}
