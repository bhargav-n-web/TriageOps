using IngestionApi.Models;

namespace IngestionApi.Services
{
    public interface IAlertSource
    {
        Task<SaveResult> SaveAsync(SourceInfo source, string dedupKey, string rawBody, CancellationToken ct);
    }
}
