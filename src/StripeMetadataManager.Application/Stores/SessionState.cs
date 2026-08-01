using System.Collections.Concurrent;
using StripeMetadataManager.Domain.Entities;

namespace StripeMetadataManager.Application.Stores;

public sealed class SessionState
{
    public CredentialState Credentials { get; } = new();
    public Guid? CurrentScanId { get; set; }
    public ScanProgress Progress { get; } = new();
    public MetadataScanResult? ScanResult { get; set; }
    public ConcurrentDictionary<Guid, MetadataScanResult> ResultCache { get; } = new();
    public Dictionary<Guid, DeletionConfirmationState> Confirmations { get; } = new();
    public Dictionary<Guid, DeletionJob> Jobs { get; } = new();
    public Dictionary<Guid, DeletionProgress> JobProgress { get; } = new();
}

public sealed class DeletionConfirmationState
{
    public required Guid Token { get; init; }
    public Guid ScanId { get; init; }
    public Domain.Enums.StripeObjectType ObjectType { get; init; }
    public required string MetadataKey { get; init; }
    public required string[] TargetObjectIds { get; init; }
    public DateTime CreatedAt { get; init; }
}

public sealed class CredentialState
{
    public string? ProtectedApiKey { get; set; }
    public string? PlainApiKey { get; set; }
    public StripeAccountContext? AccountContext { get; set; }
}
