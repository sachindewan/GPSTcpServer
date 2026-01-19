using ImTools;
using JasperFx.Events.Projections;
using Marten;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tcp.Server.Data;
using Tcp.Server.Events.Fleet;
using Tcp.Server.Events.Trip;
using Tcp.Server.TcpServer;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.AddServiceDefaults();
builder.Services.AddControllers();
// Register the TCP background service
builder.Services.AddHostedService<ClientListner>();

builder.AddNpgsqlDbContext<ApplicationDbContext>("postgresdb");
builder.Services.AddMarten(config =>
{
    var connectioString = builder.Configuration.GetConnectionString("postgresdb");
    config.Connection(connectioString);
    config.DatabaseSchemaName = "document";
    config.UseSystemTextJsonForSerialization();
    config.AutoCreateSchemaObjects = JasperFx.AutoCreate.All;

    //config.Schema.For<TripReplay>()
    //  .Identity(x => x.Id);

    if (builder.Environment.IsDevelopment())
    config.Projections.Add<TripReplayProjection>(JasperFx.Events.Projections.ProjectionLifecycle.Inline);
});

var app = builder.Build();

var serviceProvider = app.Services.GetRequiredService<IServiceProvider>();
var scope = serviceProvider.CreateScope();
var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
if (db.Database.GetPendingMigrations().Count() > 0)
{
   // db.Database.Migrate();
}
// Configure the HTTP request pipeline.

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();
app.MapGet("/register-vehicle", async (IDocumentStore store) =>
{
    using var session = store.LightweightSession();

    var vehicleId = Guid.NewGuid();

    var registered = new VehicleRegistered(
    VehicleId: vehicleId,
    RegistrationNumber: "TN-09-1234",
    Make: "Tata",
    Model: "407",
    RegisteredAt: DateTimeOffset.UtcNow);

    // Start a Vehicle stream with the first event
    session.Events.StartStream<Tcp.Server.Aggregates.Vehicle>(vehicleId, registered);

    await session.SaveChangesAsync();
});

app.MapGet("/vehicle/install-device/{vehicleid}", async (IDocumentStore store, Guid vehicleid) =>
{
    using var session = store.LightweightSession();


    var registered = new VehicleRegistered(
    VehicleId: vehicleid,
    RegistrationNumber: "TN-09-1234",
    Make: "Tata",
    Model: "407",
    RegisteredAt: DateTimeOffset.UtcNow);
    // Start a Vehicle stream with the first event
    session.Events.Append(vehicleid, registered);

    await session.SaveChangesAsync();
});


app.MapGet("/vehicle/replace-device/{vehicleid}", async (IDocumentStore store, Guid vehicleid) =>
{
    using var session = store.LightweightSession();

    var replaced = new DeviceReplaced(
        OldDeviceId: vehicleid,
        NewDeviceId: Guid.NewGuid(),
        NewImei: "987654321098765",
        ReplacedAt: DateTimeOffset.UtcNow);

    // You can append multiple events in one call if needed
    session.Events.Append(vehicleid, replaced);

    await session.SaveChangesAsync();
});

app.MapGet("/vehicle/deactivate/{vehicleid}", async (IDocumentStore store, Guid vehicleid) =>
{
    using var session = store.LightweightSession();

    var deactivated = new VehicleDeactivated(
        Reason: "Contract ended",
        vehicleid,
        DeactivatedAt: DateTimeOffset.UtcNow);

    session.Events.Append(vehicleid, deactivated);

    await session.SaveChangesAsync();
});


app.MapGet("/vehicle/{vehicleid}", async (IDocumentStore store, Guid vehicleid) =>
{
    using var session = store.QuerySession();

    var vehicle = await session.Events.AggregateStreamAsync<Tcp.Server.Aggregates.Vehicle>(vehicleid);
    return Results.Ok(vehicle);
});


app.MapGet("/trip-started/{vehicleId}", async (IDocumentStore store, Guid vehicleId) =>
{
    // starting a trip (first event in stream)
    using var session = store.LightweightSession();

    var tripId = Guid.NewGuid();
    var timestamp = DateTimeOffset.UtcNow;
    session.Events.StartStream<Tcp.Server.Events.Trip.Trip>(tripId, new TripStarted(
        TripId: tripId,
        VehicleId: vehicleId,
        StartedAt: timestamp,
        StartLat: 1.8,
        StartLon: 2.87));

    await session.SaveChangesAsync();
});

app.MapGet("/moving/{tripId}/{speed}", async (IDocumentStore store, Guid tripId, int speed) =>
{
    // starting a trip (first event in stream)
    using var session = store.LightweightSession();
    var timestamp = DateTimeOffset.UtcNow;
    //over speed
    if (speed > 25)
    {
        session.Events.Append(tripId, new OverspeedDetected(
        TripId: tripId,
        At: timestamp,
        Latitude: 1.0,
        Longitude: 2.00,
        Speed: speed,
        Limit: 25));
    }
    else
    {
        session.Events.Append(tripId, new TripLocationRecorded(
        TripId: tripId,
        At: timestamp,
        Latitude: 1.90,
        Longitude: 32.0,
        Speed: speed));
    }


    await session.SaveChangesAsync();
});

app.MapGet("/stop/{tripId}", async (IDocumentStore store, Guid tripId) =>
{
    using var session = store.LightweightSession();
    var timestamp = DateTimeOffset.UtcNow;
    session.Events.Append(tripId, new StopDetected(
        TripId: tripId,
        StartedAt: timestamp,
        EndedAt: null,        // or set when stop ends
        Latitude: 1.00,
        Longitude: 2.000));

    await session.SaveChangesAsync();
});

app.MapGet("/trip-end/{tripId}", async (IDocumentStore store, Guid tripId) =>
{
    using var session = store.LightweightSession();
    var timestamp = DateTimeOffset.UtcNow;
    session.Events.Append(tripId, new TripEnded(
      TripId: tripId,
      EndedAt: timestamp,
      EndLat: 2.00,
      EndLon: 3.00));

    await session.SaveChangesAsync();
});

app.MapGet("{tripId:guid}/replay", async (IDocumentStore store,Guid tripId) =>
{
    using var _query = store.QuerySession();
    var replay = await _query.LoadAsync<TripReplay>(tripId);
    if (replay == null) return Results.NotFound();
    return Results.Ok(replay);
});

app.MapGet("{tripId:guid}/trips", async (IDocumentStore store, Guid tripId) =>
{
    using var _query = store.QuerySession();
    var trip = await _query.Events.AggregateStreamAsync<Tcp.Server.Events.Trip.Trip>(tripId);
    if (trip == null) return Results.NotFound();
    return Results.Ok(trip);
});

app.MapDefaultEndpoints();
app.Run();
