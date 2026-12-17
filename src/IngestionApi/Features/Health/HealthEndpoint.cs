using Dapper;
using Npgsql;

namespace IngestionApi.Features.Health;

public static class HealthEndpoint
{
    public static void MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

        app.MapGet("/health/ready", async (NpgsqlDataSource db, ILogger<NpgsqlDataSource> logger, CancellationToken ct) =>
        {
            try
            {
                await using var conn = await db.OpenConnectionAsync(ct);
                await conn.ExecuteScalarAsync<int>(new CommandDefinition("select 1", cancellationToken: ct));
                return Results.Ok(new { status = "ok" });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Database health check failed");
                return Results.Problem("Database unavailable", statusCode: 503);
            }
        });
    }
}
