using StripeMetadataManager.Domain.Enums;

namespace StripeMetadataManager.Domain.Entities;

public sealed class MetadataScanResult
{
    public Guid ScanId { get; init; }
    public DateTime StartedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
    public ScanStatus Status { get; init; }
    public IReadOnlyList<MetadataKeyFinding> Findings { get; init; } = [];
    public Dictionary<StripeObjectType, int> ObjectTypeTotals { get; init; } = new();
    public IReadOnlyList<ScanError> Errors { get; init; } = [];
}

public sealed class ScanError
{
    public required StripeObjectType ObjectType { get; init; }
    public required string Message { get; init; }
    public bool IsFatal { get; init; }
}
