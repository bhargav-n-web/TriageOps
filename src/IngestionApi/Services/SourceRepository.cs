using Dapper;
using IngestionApi.Models;
using Npgsql;

namespace IngestionApi.Services
{
    public class SourceRepository : ISourceRepository
    {
        private readonly NpgsqlDataSource _db;
        public SourceRepository(NpgsqlDataSource db) => _db = db;

        public async Task<SourceInfo?> FindByIdAsync(Guid id, CancellationToken ct)
        {
            const string sql = @"select id as Id, tenant_id as TenantId, kind as Kind,
                                        secret_hash as SecretHash, is_active as IsActive
                                 from alert_sources where id = @id";
            await using var conn = await _db.OpenConnectionAsync(ct);
            return await conn.QuerySingleOrDefaultAsync<SourceInfo>(
                new CommandDefinition(sql, new { id }, cancellationToken: ct));
        }
    }
}
