using Marten;
using Marten.Internal.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
//using NetTopologySuite;
//using NetTopologySuite.Geometries;
using OpenTelemetry.Trace;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Tcp.Server.Data;

namespace Tcp.Server.TcpServer
{
    public class TcpEchoService : BackgroundService
    {
        private static ConcurrentDictionary<string, string> _clients = new ConcurrentDictionary<string, string>();
        // private static readonly GeometryFactory GeometryFactory = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);

        private readonly int _port = 5001; // choose your TCP port
        private TcpListener? _listener;

        private readonly ApplicationDbContext _db;
        private readonly IServiceProvider _serviceProvider;
        public TcpEchoService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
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

                _ = HandleClientAsync(client, stoppingToken); // fire-and-forget per connection
            }
        }
        //private async Task HandleClientAsync(TcpClient client, CancellationToken token)
        //{
        //    await using var stream = client.GetStream();
        //    var buffer = new byte[1024];

        //    // Read once, echo back; you can loop for a chat-like protocol
        //    int read = await stream.ReadAsync(buffer, 0, buffer.Length, token);
        //    if (read <= 0)
        //        return;

        //    var receivedText = Encoding.UTF8.GetString(buffer, 0, read);
        //    Console.WriteLine($"TCP received: {receivedText}");

        //    var responseText = $"ECHO: {receivedText}";
        //    var responseBytes = Encoding.UTF8.GetBytes(responseText);
        //    await stream.WriteAsync(responseBytes, 0, responseBytes.Length, token);

        //    client.Close();
        //}

        public async Task IngestAsync(DeviceMessage msg, CancellationToken ct)
        {
            using var scope = _serviceProvider.CreateScope();
            var _db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var store = scope.ServiceProvider.GetRequiredService<IDocumentStore>();
            var session = store.LightweightSession();

            var vehicle = await session.LoadAsync<Vehicle>(msg.Id, ct);

            if (vehicle == null)
            {
                vehicle = new Vehicle
                {
                    Id = msg.Id,
                    DeviceId = msg.DeviceId,
                    PlateNumber = msg.DeviceId, // placeholder; real value comes from backoffice
                    Model = null,
                    GroupId = null
                };

                session.Store(vehicle);
                // no SaveChanges yet; keep everything in one transaction
            }

            // 1. Upsert Vehicle (based on DeviceId)

            //var vehicle = await _db.Vehicles
            //    .SingleOrDefaultAsync(v => v.DeviceId == msg.DeviceId, ct);

            //if (vehicle == null)
            //{
            //    vehicle = new Vehicle
            //    {
            //        Id = Guid.NewGuid(),
            //        DeviceId = msg.DeviceId,
            //        PlateNumber = msg.DeviceId, // placeholder; real value comes from backoffice
            //        Model = null,
            //        GroupId = null
            //    };

            //    _db.Vehicles.Add(vehicle);
            //    // no SaveChanges yet; keep everything in one transaction
            //}

            // 2. Build geometry from lat/lon
            // Point point = GeometryFactory.CreatePoint(new Coordinate(msg.Lon, msg.Lat));


            bool ignitionOn = msg.Speed > 0; // until you get real ignition flag from device

            // 3. Insert raw position (vehicle_positions)
            var position = new VehiclePosition
            {
                Id = vehicle.Id,
                Vehicle = vehicle,
                Time = msg.UtcTime,
                Lat = msg.Lat,
                Lon = msg.Lon,
                Speed = msg.Speed,
                Heading = 0,          // unknown – populate when available
                IgnitionOn = ignitionOn,
                //Pos = point,
                RawPayload = null       // or JsonSerializer.SerializeToDocument(msg)
            };
            //_db.VehiclePositions.Add(position);

            session.Store<VehiclePosition>(position);

            // 4. Upsert last position (vehicle_last_position)
            // var last = await _db.VehicleLastPositions.SingleOrDefaultAsync(x => x.VehicleId == vehicle.Id, ct);

            var last = await session.LoadAsync<VehicleLastPosition>(vehicle.Id);

            string status = ComputeStatus(msg.Speed);

            if (last == null)
            {
                last = new VehicleLastPosition
                {
                    Id = vehicle.Id,
                    Time = msg.UtcTime,
                    Lat = msg.Lat,
                    Lon = msg.Lon,
                    Speed = msg.Speed,
                    IgnitionOn = ignitionOn,
                    //Pos = point,
                    Status = status
                };
                //_db.VehicleLastPositions.Add(last);
                session.Store(last);
            }
            else if (msg.UtcTime > last.Time)
            {
                last.Time = msg.UtcTime;
                last.Lat = msg.Lat;
                last.Lon = msg.Lon;
                last.Speed = msg.Speed;
                last.IgnitionOn = ignitionOn;
                //last.Pos = point;
                last.Status = status;
            }

            //await _db.SaveChangesAsync(ct);

            await session.SaveChangesAsync();
        }

        private static string ComputeStatus(double speed)
        {
            if (speed > 5) return "moving";
            if (speed > 0) return "rolling";
            return "stopped";
        }

        private async Task HandleClientAsync(TcpClient client, CancellationToken token)
        {

            await using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
            using var writer = new StreamWriter(stream, Encoding.UTF8, leaveOpen: true)
            {
                AutoFlush = true
            };

            // Loop so client can send multiple messages on same connection
            while (!token.IsCancellationRequested && client.Connected)
            {
                var line = await reader.ReadLineAsync();
                if (line == null) break; // client closed


                // Deserialize device message
                DeviceMessage? msg = null;
                try
                {
                    using var ms = new MemoryStream(Encoding.UTF8.GetBytes(line));
                    msg = await JsonSerializer.DeserializeAsync<DeviceMessage>(ms);
                    _ = IngestAsync(msg, token);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Invalid JSON: {ex.Message}");
                    await writer.WriteLineAsync("ERR: invalid json");
                    continue;
                }

                if (msg is not null)
                {
                    Console.WriteLine(
                        $"Device {msg.DeviceId} at ({msg.Lat},{msg.Lon}) speed {msg.Speed} @ {msg.UtcTime:O}");

                    _clients.AddOrUpdate(msg.DeviceId, client.Client.RemoteEndPoint?.ToString() ?? "unknown",
                        (key, oldValue) => client.Client.RemoteEndPoint?.ToString() ?? "unknown");
                    // TODO: push to DB / queue here
                    await writer.WriteLineAsync("OK"); // simple ACK


                }
            }

            client.Close();
        }

        public override Task StopAsync(CancellationToken cancellationToken)
        {
            var _ = Console.Out.WriteLineAsync("TCP server stopping...");
            _clients.AddOrUpdate("Server", "Stopped",
                (key, oldValue) => "Stopped");
            _listener?.Stop();
            return base.StopAsync(cancellationToken);
        }

        public class DeviceMessage
        {
            public Guid Id { get; set; } = Guid.NewGuid();
            public string DeviceId { get; set; } = default!;
            public double Lat { get; set; }
            public double Lon { get; set; }
            public double Speed { get; set; }
            public DateTime UtcTime { get; set; }
        }
    }
}
