using Dapper;
using IngestionApi.Models;
using Npgsql;
using NpgsqlTypes;
using System.Data;
using System.Text.Json;

namespace IngestionApi.Services
{
    public class AlertSource:IAlertSource
    {
        private readonly NpgsqlDataSource _db;
        public AlertSource(NpgsqlDataSource db)
        {
            _db = db;
        }
        public async Task<SaveResult> SaveAsync(SourceInfo source, string dedupKey, string rawBody, CancellationToken ct)
        {
            using var conn = await _db.OpenConnectionAsync(ct);
            var parameters = new DynamicParameters();
            parameters.Add("param_tenant_id", source.TenantId);
            parameters.Add("param_source_id", source.Id);
            parameters.Add("param_dedup_key", dedupKey);
            parameters.Add("param_payload", rawBody);
            parameters.Add("param_result", dbType: DbType.String, direction: ParameterDirection.InputOutput);
            parameters.Add("param_alert_id", dbType: DbType.Guid, direction: ParameterDirection.InputOutput);
            try
            {
                await conn.ExecuteAsync("CALL recieve_alerts(@param_tenant_id, @param_source_id, @param_dedup_key, @param_payload::jsonb, @param_result, @param_alert_id)", parameters);
                string status = parameters.Get<string>("param_result");
                if (!string.IsNullOrEmpty(status) || status.Equals("duplicate"))
                    return SaveResult.Duplicate;
                return SaveResult.Saved;
            }
            catch (Exception ex) {

                return SaveResult.Failed;
            }
        }
    }
}
