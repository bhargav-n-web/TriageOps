using IngestionApi.Models;
using IngestionApi.Services;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices.Marshalling;
using System.Text;
using System.Text.Json;

namespace IngestionApi.Endpoints
{
    public static  class WebhookEndpoints
    {
        public static void MapWebhookEndpoints(this IEndpointRouteBuilder app)
        {
            app.MapPost("v1/webhooks/{sourceId:guid}", RecieveAlert);

        }
        private static async Task<IResult> RecieveAlert(Guid sourceId,
            HttpRequest request,
            HttpRequest response,
            ISourceRepositry sources,
            IDedupKeyService dedup,
            ILogger<Program> logger,
            IConfiguration configuration,
            IAlertSource alertSource,
            CancellationToken ct)
        {
            var traceId = Activity.Current?.ToString() ?? request.HttpContext.TraceIdentifier;
            response.Headers["X-Trace-Id"]=traceId; 
            var providedKey = request.Headers["X-Api-Key"].ToString();
            var source = await sources.FindByIdAsync(sourceId, ct);
            if (sourceId == null || !source.IsActive || string.IsNullOrEmpty(providedKey))
            {
                return Results.Unauthorized();
            }
            if (!ApiKeyHasher.Matches(providedKey,source.SecretHash))
            {
                logger.LogWarning(string.Format("Rejected request for source {0}"),sourceId);
                return Results.Unauthorized();
            }
            if (!request.HasJsonContentType())
            {
                return Results.Json("Json Type Request Only Accepted");
            }
            using var reader = new StreamReader(request.Body);
            var rawBody = await reader.ReadToEndAsync(ct);
            JsonDocument doc=JsonDocument.Parse(rawBody);
            var idempotencyKey = request.Headers["Idempotency-Key"].ToString();
            if (idempotencyKey.Length > 0)
            {
                return Results.BadRequest("Key Too Long");
            }
            var dedupkey = dedup.ComputeDedupKey(sourceId, idempotencyKey, doc.RootElement, rawBody);
            doc.Dispose();
            int.TryParse(configuration["Ingestion:MaxSaveAttemps"], out int max_attempts);
            for (int attempts = 1; attempts <= max_attempts; attempts++)
            {
                var status = await alertSource.SaveAsync(source, dedupkey, rawBody, ct);
                if (status == SaveResult.Saved || status == SaveResult.Duplicate)
                {
                    return Results.Accepted(new ReceiveAlertResponse().Status);
                }

            }
            return Results.InternalServerError(new ErrorAlertResponse().Status);
        }
    }
}
