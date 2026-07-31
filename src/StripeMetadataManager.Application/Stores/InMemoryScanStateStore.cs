using StripeMetadataManager.Domain.Entities;
using StripeMetadataManager.Domain.Enums;

namespace StripeMetadataManager.Application.Stores;

public sealed class InMemoryScanStateStore : IScanStateStore
{
    public Guid? CurrentScanId { get; set; }
    public ScanProgress Progress { get; } = new();
    public MetadataScanResult? ScanResult { get; set; }

    public void Clear()
    {
        CurrentScanId = null;
        ScanResult = null;
        Progress.Status = ScanStatus.NotStarted;
        Progress.CurrentObjectType = null;
        Progress.ProcessedObjectCount = 0;
        Progress.CompletedObjectTypes = 0;
        Progress.TotalObjectTypes = 0;
        Progress.LastUpdatedAt = DateTime.UtcNow;
    }
}
