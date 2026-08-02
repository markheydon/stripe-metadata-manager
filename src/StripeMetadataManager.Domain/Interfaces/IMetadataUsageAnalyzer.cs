using StripeMetadataManager.Domain.Entities;
using StripeMetadataManager.Domain.Enums;

namespace StripeMetadataManager.Domain.Interfaces;

public interface IMetadataUsageAnalyzer
{
    IReadOnlyList<MetadataKeyFinding> Analyze(
        IReadOnlyDictionary<StripeObjectType, IReadOnlyList<StripeObjectSnapshot>> snapshots,
        decimal underusedThresholdPercent = 10);
}
