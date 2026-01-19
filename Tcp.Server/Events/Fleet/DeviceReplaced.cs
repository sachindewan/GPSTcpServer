namespace Tcp.Server.Events.Fleet
{
    public record DeviceReplaced(
     Guid OldDeviceId,
     Guid NewDeviceId,
     string NewImei,
     DateTimeOffset ReplacedAt) 
    {

    }
}
