namespace Tcp.Server.Events.Fleet
{
    public record DeviceInstalled(
     Guid DeviceId,
     string Imei,
     DateTimeOffset InstalledAt
 );
}
