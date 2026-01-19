using Tcp.Server.Events.Fleet;

namespace Tcp.Server.Aggregates
{
    public class Vehicle
    {
        public Guid Id { get; private set; }
        public string RegistrationNumber { get; private set; } = default!;
        public string Make { get; private set; } = default!;
        public string Model { get; private set; } = default!;
        public bool IsActive { get; private set; }

        public Guid? CurrentDeviceId { get; private set; }
        public string? CurrentDeviceImei { get; private set; }
        public DateTimeOffset? DeviceInstalledAt { get; private set; }

        public DateTimeOffset RegisteredAt { get; private set; }
        public DateTimeOffset? DeactivatedAt { get; private set; }
        public string? DeactivationReason { get; private set; }

        // First event in the stream
        public static Vehicle Create(VehicleRegistered e)
        {
            return new Vehicle
            {
                Id = e.VehicleId,
                RegistrationNumber = e.RegistrationNumber,
                Make = e.Make,
                Model = e.Model,
                RegisteredAt = e.RegisteredAt,
                IsActive = true
            };
        }

        // Subsequent events
        public Vehicle Apply(DeviceInstalled e)
        {
            CurrentDeviceId = e.DeviceId;
            CurrentDeviceImei = e.Imei;
            DeviceInstalledAt = e.InstalledAt;
            return this;
        }

        public Vehicle Apply(DeviceReplaced e)
        {
            CurrentDeviceId = e.NewDeviceId;
            CurrentDeviceImei = e.NewImei;
            DeviceInstalledAt = e.ReplacedAt;
            return this;
        }

        public Vehicle Apply(VehicleDeactivated e)
        {
            IsActive = false;
            DeactivatedAt = e.DeactivatedAt;
            DeactivationReason = e.Reason;
            return this;
        }
    }

}
