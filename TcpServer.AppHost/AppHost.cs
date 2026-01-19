using k8s.Models;

var builder = DistributedApplication.CreateBuilder(args);

var postgresServer = builder.AddPostgres("postgres")
                                .WithDataVolume()
                                .WithLifetime(ContainerLifetime.Persistent)
                                .WithPgAdmin();

var postgresdb = postgresServer.AddDatabase("postgresdb", "vtrack");

var tcpserver = builder.AddProject<Projects.Tcp_Server>("tcpservice")
    .WaitFor(postgresdb)
    .WithReference(postgresdb);

//var client1 = builder.AddProject<Projects.TcpClient>("tcpclinet").WaitFor(tcpserver);

//var client2 = builder.AddProject<Projects.TcpClient2>("tcpclinet2").WaitFor(tcpserver);

//var deviceClient = builder.AddProject<Projects.DeviceClient>("deviceClient").WaitFor(tcpserver);

//var devTunnel = builder.AddDevTunnel("tecpservertunnel").WithAnonymousAccess();

//devTunnel.WithReference(tcpserver).WithReference(postgresdb).WaitFor(tcpserver);

var tempservice = builder.AddProject<Projects.TempService>("tempservice");

//var devTunnel = builder.AddDevTunnel("tecpservertunnel").WithAnonymousAccess();

//devTunnel.WithReference(tcpserver).WithReference(postgresdb).WaitFor(tcpserver);

builder.AddYarp("gateway").WithConfiguration(builder =>
{
    builder.AddRoute("/profile/{**catch-all}", tempservice);
}).WithEnvironment("ASPNETCORE_URLS", "http://*:8001")
      .WithEndpoint(port: 8001, targetPort: 8001, "http", name: "gateway", isExternal: true);

builder.Build().Run();
