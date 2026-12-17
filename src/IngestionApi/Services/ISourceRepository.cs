using IngestionApi.Models;
namespace IngestionApi.Services
{
    public interface ISourceRepositry
    {
        Task<SourceInfo?> FindByIdAsync(Guid id, CancellationToken ct);
    }
}
