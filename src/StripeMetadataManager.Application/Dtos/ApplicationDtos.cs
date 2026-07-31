namespace StripeMetadataManager.Application.Dtos;

public sealed class ConnectionResult
{
    public bool Succeeded { get; init; }
    public string? AccountId { get; init; }
    public bool LiveMode { get; init; }
    public string? ErrorMessage { get; init; }
}

public sealed class ScanProgressDto
{
    public Guid? ScanId { get; init; }
    public required string Status { get; init; }
    public string? CurrentObjectType { get; init; }
    public int ProcessedObjectCount { get; init; }
    public int CompletedObjectTypes { get; init; }
    public int TotalObjectTypes { get; init; }
}

public sealed class MetadataScanResultDto
{
    public Guid ScanId { get; init; }
    public DateTime StartedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
    public required string Status { get; init; }
    public MetadataKeyFindingDto[] Findings { get; init; } = [];
    public Dictionary<string, int> ObjectTypeTotals { get; init; } = new();
    public ScanErrorDto[] Errors { get; init; } = [];
}

public sealed class MetadataKeyFindingDto
{
    public required string ObjectType { get; init; }
    public required string Key { get; init; }
    public int TotalObjectCount { get; init; }
    public int ObjectsWithKeyCount { get; init; }
    public decimal UsagePercent { get; init; }
    public bool IsUnderused { get; init; }
    public string[] SampleObjectIds { get; init; } = [];
}

public sealed class MetadataKeyFindingDetailDto
{
    public required string ObjectType { get; init; }
    public required string Key { get; init; }
    public int TotalObjectCount { get; init; }
    public int ObjectsWithKeyCount { get; init; }
    public decimal UsagePercent { get; init; }
    public bool IsUnderused { get; init; }
    public string[] AffectedObjectIds { get; init; } = [];
}

public sealed class ScanErrorDto
{
    public required string ObjectType { get; init; }
    public required string Message { get; init; }
    public bool IsFatal { get; init; }
}

public sealed class DeletionPreviewDto
{
    public required string ObjectType { get; init; }
    public required string MetadataKey { get; init; }
    public int AffectedCount { get; init; }
    public Guid ConfirmationToken { get; init; }
}

public sealed class DeletionProgressDto
{
    public Guid JobId { get; init; }
    public int ProcessedCount { get; init; }
    public int TotalCount { get; init; }
    public required string Status { get; init; }
}

public sealed class DeletionResultDto
{
    public Guid JobId { get; init; }
    public required string Status { get; init; }
    public int SuccessCount { get; init; }
    public int FailureCount { get; init; }
    public ObjectDeletionFailureDto[] Failures { get; init; } = [];
}

public sealed class ObjectDeletionFailureDto
{
    public required string ObjectId { get; init; }
    public required string ObjectType { get; init; }
    public required string ErrorMessage { get; init; }
}

public sealed class StripeUpdateResult
{
    public bool Succeeded { get; init; }
    public string? ErrorMessage { get; init; }
}
