using StripeMetadataManager.Domain.Enums;

namespace StripeMetadataManager.Domain.Entities;

public sealed class DeletionJob
{
    public Guid JobId { get; init; }
    public StripeObjectType ObjectType { get; init; }
    public required string MetadataKey { get; init; }
    public IReadOnlyList<string> TargetObjectIds { get; init; } = [];
    public DeletionJobStatus Status { get; init; }
    public DateTime StartedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
    public IReadOnlyList<ObjectDeletionOutcome> Outcomes { get; init; } = [];
}

public sealed class ObjectDeletionOutcome
{
    public required string ObjectId { get; init; }
    public StripeObjectType ObjectType { get; init; }
    public bool Succeeded { get; init; }
    public string? ErrorMessage { get; init; }
}

public sealed class DeletionSummary
{
    public int SuccessCount { get; init; }
    public int FailureCount { get; init; }
    public int TotalAttempted { get; init; }
}
