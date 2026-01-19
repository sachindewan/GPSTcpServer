using Azure;
using Microsoft.AspNetCore.Mvc;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using static Tcp.Server.TcpServer.TcpEchoService;

namespace Tcp.Server.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class WeatherForecastController : ControllerBase
    {
        private static readonly string[] Summaries = new[]
        {
            "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
        };

        private readonly ILogger<WeatherForecastController> _logger;

        public WeatherForecastController(ILogger<WeatherForecastController> logger)
        {
            _logger = logger;
        }

        [HttpGet]
        public IEnumerable<WeatherForecast> Get()
        {

            return Enumerable.Range(1, 5).Select(index => new WeatherForecast
            {
                Date = DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
                TemperatureC = Random.Shared.Next(-20, 55),
                Summary = Summaries[Random.Shared.Next(Summaries.Length)]
            })
            .ToArray();
        }
        [HttpGet("sendData/TcpServer")]
        public async Task<IActionResult> SendData()
        {
            string? response = null;
            var client = new TcpClient();
            await client.ConnectAsync("localhost", 5001);

            await using var stream = client.GetStream();
            using var writer = new StreamWriter(stream, Encoding.UTF8, leaveOpen: true)
            {
                AutoFlush = true
            };


            for (int i = 0; i < 50; i++)
            {
                // Build device message
                var msg = new DeviceMessage
                {
                    DeviceId = $"DEV-{i + 1}",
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
                 response = await reader.ReadLineAsync();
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
                 response += await reader.ReadLineAsync();
               
            }
            return Ok($"Response: {response}");
        }
    }
}
