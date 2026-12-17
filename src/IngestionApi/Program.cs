using IngestionApi.Endpoints;
using IngestionApi.Features.Health;
using IngestionApi.Services;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException("Missing connection string 'Postgres'. See README.");

builder.Services.AddProblemDetails();
builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));
builder.Services.AddSingleton<ISourceRepository, SourceRepository>();
builder.Services.AddSingleton<IDedupKeyService, DedupKeyService>();
builder.Services.AddSingleton<IAlertSource, AlertSource>();

var app = builder.Build();
app.UseExceptionHandler();
app.MapGet("/", () => "TriageOps Ingestion API");
app.MapHealthEndpoints();
app.MapWebhookEndpoints();
app.Run();
