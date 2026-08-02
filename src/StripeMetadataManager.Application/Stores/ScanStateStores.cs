using StripeMetadataManager.Domain.Entities;
using StripeMetadataManager.Domain.Enums;

namespace StripeMetadataManager.Application.Stores;

public sealed class ScanProgress
{
    public ScanStatus Status { get; set; } = ScanStatus.NotStarted;
    public StripeObjectType? CurrentObjectType { get; set; }
    public int ProcessedObjectCount { get; set; }
    public int CompletedObjectTypes { get; set; }
    public int TotalObjectTypes { get; set; }
    public DateTime LastUpdatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class DeletionProgress
{
    public Guid JobId { get; set; }
    public int ProcessedCount { get; set; }
    public int TotalCount { get; set; }
    public DeletionJobStatus Status { get; set; }
}

public interface IScanStateStore
{
    Guid? CurrentScanId { get; set; }
    ScanProgress Progress { get; }
    MetadataScanResult? ScanResult { get; set; }
    void Clear();
}

public interface ISessionCredentialStore
{
    bool HasCredentials { get; }
    StripeAccountContext? AccountContext { get; set; }
    void SetApiKey(string apiKey);
    string? GetApiKey();
    void Clear();
}
