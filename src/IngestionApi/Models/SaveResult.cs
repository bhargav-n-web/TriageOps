namespace IngestionApi.Models
{
    public enum SaveResult
    {
        Saved,
        Duplicate,
        /// <summary>Transient database failure; the caller may retry.</summary>
        TransientFailure
    }
}
