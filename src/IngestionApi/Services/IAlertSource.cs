using IngestionApi.Models;
using System.Text.Json;

namespace IngestionApi.Services
{
    public interface IAlertSource
    {
         Task<SaveResult> SaveAsync(SourceInfo source, string dedupKey, string rawBody, CancellationToken ct);
    }
}
