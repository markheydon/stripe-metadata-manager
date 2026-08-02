using StripeMetadataManager.Domain.Enums;

namespace StripeMetadataManager.Domain.Entities;

public sealed class StripeObjectSnapshot
{
    public required StripeObjectType ObjectType { get; init; }
    public required string ObjectId { get; init; }
    public IReadOnlyDictionary<string, string> Metadata { get; init; } = new Dictionary<string, string>();
}
