namespace Tcp.Server.Events.Fleet
{
    public record VehicleDeactivated(
      string Reason,
      Guid VehicleId,
      DateTimeOffset DeactivatedAt) 
    {
    }
}
