using IngestionApi.Models;
namespace IngestionApi.Services
{
    public interface ISourceRepository
    {
        Task<SourceInfo?> FindByIdAsync(Guid id, CancellationToken ct);
    }
}
