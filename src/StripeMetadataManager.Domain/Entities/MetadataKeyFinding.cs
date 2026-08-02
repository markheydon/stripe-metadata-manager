using StripeMetadataManager.Domain.Enums;

namespace StripeMetadataManager.Domain.Entities;

public sealed class MetadataKeyFinding
{
    public required StripeObjectType ObjectType { get; init; }
    public required string Key { get; init; }
    public int TotalObjectCount { get; init; }
    public int ObjectsWithKeyCount { get; init; }
    public decimal UsagePercent { get; init; }
    public bool IsUnderused { get; init; }
    public IReadOnlyList<string> AffectedObjectIds { get; init; } = [];
}
