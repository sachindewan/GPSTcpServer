using System.Net.Sockets;
using System.Text;
using System.Text.Json;



var client = new TcpClient();
await client.ConnectAsync("localhost", 5001);

await using var stream = client.GetStream();
using var writer = new StreamWriter(stream, Encoding.UTF8, leaveOpen: true)
{
    AutoFlush = true
};


for(int i=0;i<50;i++)
{
    // Build device message
    var msg = new DeviceMessage
    {
        DeviceId = $"DEV-{i+1}",
        Lat = 28.6139 + i * 0.01,
        Lon = 77.2090 + i * 0.01,
        Speed = 42.5 + i,
        UtcTime = DateTime.UtcNow
    };
    if (i % 5 == 0)
    {
        msg.Speed = 0;
    }
    // Serialize to JSON and send with newline as delimiter
    var json = JsonSerializer.Serialize(msg);
    await writer.WriteLineAsync(json);   // <-- one complete message
    // Optionally read response from server
    using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
    var response = await reader.ReadLineAsync();
    Console.WriteLine($"Response: {response}");
}

for (int x = 0; x < 20; x++)
{
    // Build device message
    var msg = new DeviceMessage
    {
        DeviceId = $"DEV-{1}",
        Lat = 28.6139 + x * 0.01,
        Lon = 77.2090 + x * 0.01,
        Speed = 42.5 + x,
        UtcTime = DateTime.UtcNow
    };
    if (x % 7 == 0)
    {
        msg.Speed = 0;
    }
    // Serialize to JSON and send with newline as delimiter
    var json = JsonSerializer.Serialize(msg);
    await writer.WriteLineAsync(json);   // <-- one complete message
    // Optionally read response from server
    using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
    var response = await reader.ReadLineAsync();
    Console.WriteLine($"Response: {response}");
}
// Build device message


// second client 

var client2 = new TcpClient();
await client2.ConnectAsync("localhost", 5001);

await using var stream1 = client.GetStream();
using var writer1 = new StreamWriter(stream, Encoding.UTF8, leaveOpen: true)
{
    AutoFlush = true
};

for(int j=0;j<50;j++)
{
    // Build device message
    var msg = new DeviceMessage
    {
        DeviceId = $"DEV-{j+51}",
        Lat = 28.6139 + j * 0.01,
        Lon = 77.2090 + j * 0.01,
        Speed = 42.5 + j,
        UtcTime = DateTime.UtcNow
    };
    // Serialize to JSON and send with newline as delimiter
    var json = JsonSerializer.Serialize(msg);
    await writer1.WriteLineAsync(json);   // <-- one complete message
    // Optionally read response from server
    using var reader1 = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
    var response1 = await reader1.ReadLineAsync();
    Console.WriteLine($"Response: {response1}");
    Thread.Sleep(500);
}



public class DeviceMessage
{
    public string DeviceId { get; set; } = default!;
    public double Lat { get; set; }
    public double Lon { get; set; }
    public double Speed { get; set; }
    public DateTime UtcTime { get; set; }
}