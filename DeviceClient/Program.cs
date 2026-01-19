using System.Net.Sockets;
using System.Text;
using System.Buffers.Binary;

string serverIp = "20.192.170.9";
int serverPort = 5000;

int deviceCount = 3;       // number of simulated devices
int sendIntervalMs = 1000;  // per-device send interval

Console.WriteLine($"Starting GPS load test: {deviceCount} devices");

var tasks = new List<Task>();

for (int i = 0; i < deviceCount; i++)
{
    int deviceIndex = i;

    tasks.Add(Task.Run(async () =>
    {
        using var client = new TcpClient();
        await client.ConnectAsync(serverIp, serverPort);

        using NetworkStream stream = client.GetStream();

        string protocol = (deviceIndex % 3) switch
        {
            0 => "GT06",
            1 => "NMEA",
            _ => "TELTONIKA"
        };


        Console.WriteLine($"Device {deviceIndex} connected using {protocol}");

        while (true)
        {
            byte[] payload = protocol switch
            {
                "GT06" => BuildGt06(deviceIndex),
                "NMEA" => BuildNmea(deviceIndex),
                "TELTONIKA" => BuildTeltonika(deviceIndex),
                _ => Array.Empty<byte>()
            };

            await stream.WriteAsync(payload);
            await Task.Delay(sendIntervalMs);
        }
    }));
}

await Task.WhenAll(tasks);


static byte[] BuildGt06(int deviceIndex)
{
    string imei = $"8600000000{deviceIndex:D4}";
    double lat = 28.6 + deviceIndex * 0.0001;
    double lon = 77.2 + deviceIndex * 0.0001;
    int speed = Random.Shared.Next(0, 120);

    string msg =
        $"(imei:{imei},lat:{lat:F6},lon:{lon:F6},speed:{speed})";

    return Encoding.ASCII.GetBytes(msg);
}


static byte[] BuildNmea(int deviceIndex)
{
    // Fake but structurally valid RMC
    string time = DateTime.UtcNow.ToString("HHmmss.00");
    string date = DateTime.UtcNow.ToString("ddMMyy");

    string msg =
        $"$GPRMC,{time},A,2836.000,N,07712.000,E,10.5,0.0,{date},,,A*68\r\n";

    return Encoding.ASCII.GetBytes(msg);
}

static byte[] BuildTeltonika(int deviceIndex)
{
    byte[] buffer = new byte[4 + 4 + 1 + 1 + 8 + 1 + 4 + 4 + 2 + 2 + 1 + 2];

    int offset = 0;

    // Preamble
    offset += 4;

    // Data length (ignored by your parser)
    BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(offset, 4), 0);
    offset += 4;

    // Codec
    buffer[offset++] = 0x08;

    // Record count
    buffer[offset++] = 0x01;

    // Timestamp
    long ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    BinaryPrimitives.WriteInt64BigEndian(buffer.AsSpan(offset, 8), ts);
    offset += 8;

    // Priority
    buffer[offset++] = 0x00;

    // Longitude / Latitude
    int lon = (int)((77.2 + deviceIndex * 0.0001) * 1e7);
    int lat = (int)((28.6 + deviceIndex * 0.0001) * 1e7);

    BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(offset, 4), lon);
    offset += 4;

    BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(offset, 4), lat);
    offset += 4;

    // Altitude
    offset += 2;

    // Angle
    offset += 2;

    // Satellites
    buffer[offset++] = 8;

    // Speed
    BinaryPrimitives.WriteInt16BigEndian(buffer.AsSpan(offset, 2), 60);

    return buffer;
}
