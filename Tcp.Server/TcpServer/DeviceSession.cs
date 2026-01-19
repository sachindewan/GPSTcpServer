using System.Net.Sockets;

namespace Tcp.Server.TcpServer
{
    public class DeviceSession
    {
        public TcpClient Client { get; init; }
        public NetworkStream Stream { get; init; }

        public string? Protocol { get; set; }
        public string? DeviceId { get; set; }

        public bool ProtocolDetected => Protocol != null;
    }

    public class GpsMessage
    {
        public string? Id { get; set; }
        public string DeviceId { get; init; } = default!;
        public string Protocol { get; init; } = default!;
        public double Latitude { get; init; }
        public double Longitude { get; init; }
        public double SpeedKmh { get; init; }
        public DateTimeOffset Timestamp { get; init; }

        public string data { get; set; }
    }
}
