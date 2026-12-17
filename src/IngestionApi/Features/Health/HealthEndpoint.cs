using Dapper;
using IngestionApi.Features.Health.Model;
using Npgsql;
using System.Diagnostics;
using System.Linq;
namespace IngestionApi.Features.Health;
public static class HealthEndpoint
{
    public static void MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", () =>
        {
            return Results.Ok(new { status = "ok" });
        });
        app.MapGet("/health/db",async (NpgsqlDataSource db) =>
        {
            try
            {
                await using var conn = await db.OpenConnectionAsync();
                var tenants = await conn.QueryAsync<Tenant>("select Name from tenants");

                return Results.Ok(tenants);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
                return Results.Problem( "Not able to connect to db");
            }
        });
    }
}

