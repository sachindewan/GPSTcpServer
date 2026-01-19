namespace Tcp.Server.Events.Fleet
{
    public record VehicleRegistered(
        Guid VehicleId,
        string RegistrationNumber,
        string Make,
        string Model,
        DateTimeOffset RegisteredAt
    ) 
    {
    }
}
