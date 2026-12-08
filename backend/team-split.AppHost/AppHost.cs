var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithDataVolume()
    .WithLifetime(ContainerLifetime.Persistent);

var db = postgres.AddDatabase("teamsplit");

var googleClientId = builder.AddParameter("google-client-id", secret: false);
var authSecret = builder.AddParameter("auth-secret", secret: true);

#pragma warning disable ASPIREDOTNETPROJECT001
var api = builder.AddDotnetProject("api", "../TeamSplit.Api/TeamSplit.Api.csproj")
    .WithReference(db)
    .WithEnvironment("DATABASE_URL", db)
    .WithEnvironment("GOOGLE_CLIENT_ID", googleClientId)
    .WithEnvironment("AUTH_SECRET", authSecret)
    .WithHttpHealthCheck("/health")
    .WithExternalHttpEndpoints();
#pragma warning restore ASPIREDOTNETPROJECT001

builder.AddViteApp("web", "../../frontend")
    .WithReference(api)
    .WaitFor(api)
    .WithEnvironment("VITE_API_URL", api.GetEndpoint("http"))
    // Pin to 7070 so it matches the Google OAuth "Authorized JavaScript origin" configured for local dev.
    .WithEndpoint("http", e => e.Port = 7070)
    .WithExternalHttpEndpoints();

builder.Build().Run();

