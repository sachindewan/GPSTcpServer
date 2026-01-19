//using NetTopologySuite.Geometries;
using System.Text.Json;

namespace Tcp.Server.Data;
public class VehiclePosition
{
    public Guid Id { get; set; }          // surrogate PK (optional but handy)

    public DateTime Time { get; set; }    // timestamptz
    public Guid VehicleId { get; set; }
    public Vehicle Vehicle { get; set; } = default!;

    public double Lat { get; set; }
    public double Lon { get; set; }

    public double Speed { get; set; }     // e.g., km/h
    public double Heading { get; set; }   // degrees

    public bool IgnitionOn { get; set; }

    //public GeoPoint Location { get; set; }


    // geometry(Point, 4326)
    //[Column(TypeName = "geometry (Point, 4326)")]
    //public Point Pos { get; set; } = default!;  // PostGIS mapping via NetTopologySuite [web:150][web:167]

    // raw_payload jsonb – raw device packet
    public JsonDocument? RawPayload { get; set; }
}
public readonly struct GeoPoint
{
    public double Lat { get; }
    public double Lon { get; }

    public GeoPoint(double lat, double lon)
    {
        Lat = lat;
        Lon = lon;
    }
}
