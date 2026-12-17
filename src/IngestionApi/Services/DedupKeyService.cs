using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace IngestionApi.Services
{
    public class DedupKeyService : IDedupKeyService
    {
        public string ComputeDedupKey(Guid sourceId, string? idempotencyKey, JsonElement payload, string rawBody)
        {
            // 1. Caller-supplied Idempotency-Key wins
            if (!string.IsNullOrWhiteSpace(idempotencyKey))
                return $"{sourceId}:header:{idempotencyKey}";

            // 2. Alertmanager/Grafana style alert fields
            if (payload.ValueKind == JsonValueKind.Object && payload.TryGetProperty("fingerprint", out _))
            {
                var fingerprint = Get(payload, "fingerprint");
                var startsAt = Get(payload, "startsAt");
                var status = Get(payload, "status");
                return $"{sourceId}:{fingerprint}:{startsAt}:{status}";
            }

            // 3. Fallback: hash of the exact body bytes
            return $"{sourceId}:body:{HashBody(rawBody)}";
        }

        private static string Get(JsonElement payload, string name) =>
            payload.TryGetProperty(name, out var value) ? value.ToString() : "";

        private static string HashBody(string rawBody)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawBody));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }
    }
}
