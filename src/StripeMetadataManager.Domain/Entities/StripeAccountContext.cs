namespace StripeMetadataManager.Domain.Entities;

public sealed class StripeAccountContext
{
    public required string AccountId { get; init; }
    public bool LiveMode { get; init; }
    public DateTime ConnectedAt { get; init; }
}
