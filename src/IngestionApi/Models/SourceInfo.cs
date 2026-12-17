namespace IngestionApi.Models
{
    public class SourceInfo
    {
        public Guid Id { get; set; }
        public Guid TenantId { get; set; }
        public string Kind { get; set; } = "";
        public string SecretHash { get; set; } = "";
        public bool IsActive { get; set; }
    }
}
