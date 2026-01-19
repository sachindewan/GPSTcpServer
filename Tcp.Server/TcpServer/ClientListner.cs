using Marten;
using Marten.Internal.Storage;
using System.Buffers.Binary;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Tcp.Server.TcpServer
{
    public class ClientListner : BackgroundService
    {
        private readonly int _port = 5000;
        private TcpListener? _listener;
        private readonly IServiceProvider serviceProvider;
        public ClientListner(IServiceProvider serviceProvider)
        {
            this.serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _listener = new TcpListener(IPAddress.Any, _port);
            _listener.Start();

            Console.WriteLine($"TCP server listening on port {_port}");

            while (!stoppingToken.IsCancellationRequested)
            {
                // Accept a client
                var client = await _listener.AcceptTcpClientAsync(stoppingToken);
                Console.WriteLine("New device connected");

                _ = HandleClientAsync(client, stoppingToken); // fire-and-forget per connection
            }
        }

        async Task HandleClientAsync(TcpClient client,CancellationToken cancellationToken)
        {
            var session = new DeviceSession
            {
                Client = client,
                Stream = client.GetStream()
            };

            var buffer = new byte[4096];

            while (!cancellationToken.IsCancellationRequested && client.Connected)
            {
                var bytesRead = await session.Stream.ReadAsync(buffer, 0, buffer.Length);

                if (bytesRead == 0)
                    break; // device disconnected

                var data = buffer.AsSpan(0, bytesRead);

                await ProcessIncomingData(session, buffer, bytesRead);
            }

            Console.WriteLine("Device disconnected");
        }

        async Task ProcessIncomingData(DeviceSession session, byte[] buffer, int length)
        {
            ReadOnlySpan<byte> data = buffer.AsSpan(0, length);
            var id = Guid.NewGuid().ToString();
            var msg = new GpsMessage()
            {
                Id = id,
                DeviceId = id,
                data = Encoding.ASCII.GetString(data)
            };
           HandleGpsMessageAsync(msg).GetAwaiter().GetResult();
            if (!session.ProtocolDetected)
            {
                DetectProtocol(session, data);
                //return;
            }

            GpsMessage? message = session.Protocol switch
            {
                "GT06" => ParseGt06(session, data),
                "NMEA" => ParseNmea(session, data),
                "TELTONIKA" => ParseTeltonika(session, data),
                _ => null
            };

            if (message != null)
            {
                await HandleGpsMessageAsync(message);
            }
        }

        async Task HandleGpsMessageAsync(GpsMessage message)
        {
            // database
            // kafka
            // signalR
            
            // http API

            var scope = serviceProvider.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<IDocumentStore>();
            if (service == null)
            {
                Console.WriteLine(
             $"GPS | {message.Protocol} | {message.DeviceId} | {message.Latitude},{message.Longitude}");
            }
            else
            {
                message.Id = message.DeviceId;
                var session = service.LightweightSession();
                session.Store(message);
                await session.SaveChangesAsync();
            }
        }
        GpsMessage ParseGt06(DeviceSession session, ReadOnlySpan<byte> data)
        {
            var text = Encoding.ASCII.GetString(data);

            var parts = text.Trim('(', ')').Split(',');
            var map = parts.Select(p => p.Split(':'))
                           .ToDictionary(p => p[0], p => p[1]);

            session.DeviceId ??= map["imei"];

            return new GpsMessage
            {
                Protocol = "GT06",
                DeviceId = session.DeviceId,
                Latitude = double.Parse(map["lat"], CultureInfo.InvariantCulture),
                Longitude = double.Parse(map["lon"], CultureInfo.InvariantCulture),
                SpeedKmh = double.Parse(map["speed"], CultureInfo.InvariantCulture),
                Timestamp = DateTimeOffset.UtcNow
            };
        }



        void SendAck(DeviceSession session, string ack)
        {
            var bytes = Encoding.ASCII.GetBytes(ack);
            session.Stream.Write(bytes, 0, bytes.Length);
        }

        void DetectProtocol(DeviceSession session, ReadOnlySpan<byte> data)
        {
            // Step 1: text or binary?

            bool looksLikeText = true;

            for (int i = 0; i < data.Length; i++)
            {
                byte b = data[i];
                if (b < 0x20 || b > 0x7E)
                {
                    looksLikeText = false;
                    break;
                }
            }


            if (looksLikeText)
            {
                var text = Encoding.ASCII.GetString(data);

                if (text.StartsWith("$GP"))
                    session.Protocol = "NMEA";

                else if (text.StartsWith("(") && text.Contains("imei"))
                    session.Protocol = "GT06";

                else
                    session.Protocol = "UNKNOWN_TEXT";
            }
            else
            {
                // Teltonika-style binary
                if (data.Length > 4 && data[0] == 0x00 && data[1] == 0x00)
                    session.Protocol = "TELTONIKA";
                else
                    session.Protocol = "UNKNOWN_BINARY";
            }

            Console.WriteLine($"Detected protocol: {session.Protocol}");
        }


        GpsMessage? ParseNmea(DeviceSession session, ReadOnlySpan<byte> data)
        {
            string text = Encoding.ASCII.GetString(data);

            string[] lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);

            foreach (string line in lines)
            {
                if (!line.StartsWith("$GPRMC", StringComparison.Ordinal))
                    continue;

                string[] parts = line.Split(',');

                // RMC minimum length check
                if (parts.Length < 8 || parts[2] != "A")
                    continue;

                double lat = ParseNmeaLatitude(parts[3], parts[4]);
                double lon = ParseNmeaLongitude(parts[5], parts[6]);

                double speedKnots = double.Parse(parts[7], CultureInfo.InvariantCulture);
                double speedKmh = speedKnots * 1.852;

                session.DeviceId ??= "NMEA-DEVICE";

                return new GpsMessage
                {
                    Protocol = "NMEA",
                    DeviceId = session.DeviceId,
                    Latitude = lat,
                    Longitude = lon,
                    SpeedKmh = speedKmh,
                    Timestamp = DateTimeOffset.UtcNow
                };
            }

            return null;
        }


        double ParseNmeaLatitude(string value, string hemisphere)
        {
            // DDMM.MMMM
            var degrees = double.Parse(value[..2], CultureInfo.InvariantCulture);
            var minutes = double.Parse(value[2..], CultureInfo.InvariantCulture);

            var result = degrees + (minutes / 60);
            return hemisphere == "S" ? -result : result;
        }

        double ParseNmeaLongitude(string value, string hemisphere)
        {
            // DDDMM.MMMM
            var degrees = double.Parse(value[..3], CultureInfo.InvariantCulture);
            var minutes = double.Parse(value[3..], CultureInfo.InvariantCulture);

            var result = degrees + (minutes / 60);
            return hemisphere == "W" ? -result : result;
        }

        GpsMessage ParseTeltonika(DeviceSession session, ReadOnlySpan<byte> data)
        {
            int offset = 8; // preamble + length

            offset++; // codec
            byte recordCount = data[offset++];

            long timestampMs = BinaryPrimitives.ReadInt64BigEndian(data.Slice(offset, 8));
            offset += 8;

            offset++; // priority

            int lonRaw = BinaryPrimitives.ReadInt32BigEndian(data.Slice(offset, 4));
            offset += 4;

            int latRaw = BinaryPrimitives.ReadInt32BigEndian(data.Slice(offset, 4));
            offset += 4;

            offset += 7; // altitude, angle, sats

            short speed = BinaryPrimitives.ReadInt16BigEndian(data.Slice(offset, 2));

            session.DeviceId ??= "TELTONIKA";

            SendTeltonikaAck(session, recordCount);

            return new GpsMessage
            {
                Protocol = "TELTONIKA",
                DeviceId = session.DeviceId,
                Latitude = latRaw / 1e7,
                Longitude = lonRaw / 1e7,
                SpeedKmh = speed,
                Timestamp = DateTimeOffset.FromUnixTimeMilliseconds(timestampMs)
            };
        }


        void SendTeltonikaAck(DeviceSession session, byte recordCount)
        {
            var ack = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(ack, recordCount);

            session.Stream.Write(ack, 0, ack.Length);
        }


    }
}
