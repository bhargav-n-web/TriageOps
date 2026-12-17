using System.Text.Json;

namespace IngestionApi.Services
{
    public interface IDedupKeyService
    {
        string ComputeDedupKey(Guid sourceId, string? idempotencyKey, JsonElement payload, string rawBody);
    }
}
