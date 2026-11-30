using ReceptyOks.Shared;

var builder = DistributedApplication.CreateBuilder(args);

// Fixed host port so tools (SSMS, sqlpackage, scripts\Import-ProductionDatabase.ps1) can connect.
var sql = builder.AddSqlServer("sql", port: 14330)
    .WithLifetime(ContainerLifetime.Persistent)
    .WithDataVolume("receptyoks-sql-data");

// Resource name must match DatabaseExtensions.DevelopmentConnectionStringName in the API.
var database = sql.AddDatabase(GlobalConstants.APIDatabaseName, "ReceptyOks");

var api = builder.AddDotnetProject("receptyoks-api", "../ReceptyOks.Api/ReceptyOks.Api.csproj")
    .WithReference(database)
    .WaitFor(database);

// MAUI has specialized build/launch behavior that AddDotnetProject does not cover; keep the legacy API.
#pragma warning disable CS0618
builder.AddProject<Projects.ReceptyOks>("receptyoks")
    .WithReference(api)
    .WaitFor(api);
#pragma warning restore CS0618

builder.Build().Run();
