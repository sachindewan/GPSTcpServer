namespace Tcp.Server.Events
{
    public interface IVehicleLifecycleEvent
    {
        Guid VehicleId { get; }
        DateTimeOffset When { get; }
    }
}
