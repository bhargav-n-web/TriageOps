using Dapper;
using IngestionApi.Models;
using Npgsql;

namespace IngestionApi.Services
{
    public class AlertSource : IAlertSource
    {
        private readonly NpgsqlDataSource _db;
        private readonly ILogger<AlertSource> _logger;

        public AlertSource(NpgsqlDataSource db, ILogger<AlertSource> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<SaveResult> SaveAsync(SourceInfo source, string dedupKey, string rawBody, CancellationToken ct)
        {
            try
            {
                await using var conn = await _db.OpenConnectionAsync(ct);
                // receive_alert returns the new alert id, or NULL when it was a duplicate.
                // tenant_id always comes from the source row, never from the request body.
                var newId = await conn.ExecuteScalarAsync<Guid?>(new CommandDefinition(
                    "select receive_alert(@tenantId, @sourceId, @dedupKey, @payload::jsonb)",
                    new { tenantId = source.TenantId, sourceId = source.Id, dedupKey, payload = rawBody },
                    cancellationToken: ct));
                return newId.HasValue ? SaveResult.Saved : SaveResult.Duplicate;
            }
            catch (NpgsqlException ex) when (ex.IsTransient)
            {
                _logger.LogWarning(ex, "Transient database error while saving alert for source {SourceId}", source.Id);
                return SaveResult.TransientFailure;
            }
            // Anything else (bad SQL, FK violation...) is a bug: let it reach the exception handler (500).
        }
    }
}
