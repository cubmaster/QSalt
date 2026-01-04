var builder = DistributedApplication.CreateBuilder(args);

// Add SQL Server container with persistent volume
// Using a named volume instead of anonymous for better lifecycle management
var sqlServer = builder.AddSqlServer("sqlserver")
    .WithDataVolume("salt-sqlserver-data")
    .WithLifetime(ContainerLifetime.Persistent)
    .AddDatabase("saltdb");

// Add Azure Storage emulator (Azurite) for blob and queue storage
var storage = builder.AddAzureStorage("storage")
    .RunAsEmulator();
var blobs = storage.AddBlobs("blobs");
var queues = storage.AddQueues("queues");

// Add Redis cache for distributed caching
var cache = builder.AddRedis("cache");

// Add ASP.NET Core API with all dependencies
var api = builder.AddProject<Projects.SALT_Api>("api")
    .WithReference(sqlServer)
    .WithReference(blobs)
    .WithReference(queues)
    .WithReference(cache)
    .WithExternalHttpEndpoints();

// Add Angular frontend (via npm)
builder.AddNpmApp("frontend", "../Web/ChatUI.Angular", "start")
    .WithReference(api)
    .WithHttpEndpoint(env: "PORT")
    .WithExternalHttpEndpoints();

builder.Build().Run();
