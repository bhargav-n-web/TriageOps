using IngestionApi.Models;
using IngestionApi.Services;
using Microsoft.AspNetCore.Http.Features;
using System.Text.Json;

namespace IngestionApi.Endpoints
{
    public static class WebhookEndpoints
    {
        private const int MaxIdempotencyKeyLength = 200;

        // Hash of a throw-away key: lets unknown/inactive sources do the same hashing work
        // as real ones, so response time does not reveal which source ids exist.
        private static readonly string DummyHash = ApiKeyHasher.Hash("dummy");

        public static void MapWebhookEndpoints(this IEndpointRouteBuilder app)
        {
            app.MapPost("v1/webhooks/{sourceId:guid}", ReceiveAlert);
        }

        private static async Task<IResult> ReceiveAlert(
            Guid sourceId,
            HttpRequest request,
            HttpResponse response,
            ISourceRepository sources,
            IDedupKeyService dedup,
            ILogger<IAlertSource> logger,
            IConfiguration configuration,
            IAlertSource alertSource,
            CancellationToken ct)
        {
            response.Headers["X-Trace-Id"] = request.HttpContext.TraceIdentifier;

            // --- auth: same 401 for missing key, unknown source, inactive source, wrong key ---
            var providedKey = request.Headers["X-Api-Key"].ToString();
            var source = await sources.FindByIdAsync(sourceId, ct);
            var keyOk = ApiKeyHasher.Matches(providedKey, source?.SecretHash ?? DummyHash);
            if (source is null || !source.IsActive || string.IsNullOrEmpty(providedKey) || !keyOk)
            {
                // never log the key or any hash
                logger.LogWarning("Rejected webhook request for source {SourceId}", sourceId);
                return Results.Unauthorized();
            }

            // --- body checks ---
            if (!request.HasJsonContentType())
                return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);

            var maxBodyBytes = configuration.GetValue("Ingestion:MaxBodyBytes", 1_048_576);
            if (request.ContentLength > maxBodyBytes)
                return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
            var sizeFeature = request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
            if (sizeFeature is { IsReadOnly: false })
                sizeFeature.MaxRequestBodySize = maxBodyBytes;   // also covers chunked uploads

            string rawBody;
            using (var reader = new StreamReader(request.Body))
                rawBody = await reader.ReadToEndAsync(ct);

            var idempotencyKey = request.Headers["Idempotency-Key"].ToString();
            if (idempotencyKey.Length > MaxIdempotencyKeyLength)
                return Results.BadRequest("Idempotency-Key too long");

            string dedupKey;
            try
            {
                using var doc = JsonDocument.Parse(rawBody);
                dedupKey = dedup.ComputeDedupKey(sourceId, idempotencyKey, doc.RootElement, rawBody);
            }
            catch (JsonException)
            {
                return Results.BadRequest("Invalid JSON");
            }

            // --- save, retrying only transient database errors ---
            var maxAttempts = Math.Max(1, configuration.GetValue("Ingestion:MaxSaveAttempts", 3));
            var delayMs = configuration.GetValue("Ingestion:RetryDelayMs", 200);
            for (var attempt = 1; attempt <= maxAttempts; attempt++)
            {
                var result = await alertSource.SaveAsync(source, dedupKey, rawBody, ct);
                if (result is SaveResult.Saved or SaveResult.Duplicate)
                    return Results.Accepted(value: new ReceiveAlertResponse());   // 202 for new AND duplicate

                if (attempt < maxAttempts)
                    await Task.Delay(delayMs * attempt, ct);
            }

            response.Headers.RetryAfter = configuration.GetValue("Ingestion:RetryAfterSeconds", 5).ToString();
            return Results.Json(new ErrorAlertResponse(), statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }
}
