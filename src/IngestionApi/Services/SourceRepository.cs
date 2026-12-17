using Dapper;
using IngestionApi.Models;
using Npgsql;

namespace IngestionApi.Services

{
    public class SourceRepositry:ISourceRepositry
    {
        private readonly NpgsqlDataSource _db;
        public SourceRepositry(NpgsqlDataSource db)
        {
            _db = db;
        }
        public async Task<SourceInfo?> FindByIdAsync(Guid id, CancellationToken ct)
        {
            const string sqlquery = @"select id as Id ,tenant_id as TenantId,kind as Kind ,secret_hash as 
                                     SecretHash,is_Active as IsActive from alert_sources 
                                     where id= @Id";
            await using var conn = await _db.OpenConnectionAsync(ct);
            return await conn.QuerySingleOrDefaultAsync<SourceInfo?>(new CommandDefinition(sqlquery,new {id}));
        }

    }
}
