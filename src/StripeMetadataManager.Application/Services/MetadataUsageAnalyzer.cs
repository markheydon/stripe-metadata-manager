using StripeMetadataManager.Domain.Entities;
using StripeMetadataManager.Domain.Enums;
using StripeMetadataManager.Domain.Interfaces;

namespace StripeMetadataManager.Application.Services;

public sealed class MetadataUsageAnalyzer : IMetadataUsageAnalyzer
{
    public IReadOnlyList<MetadataKeyFinding> Analyze(
        IReadOnlyDictionary<StripeObjectType, IReadOnlyList<StripeObjectSnapshot>> snapshots,
        decimal underusedThresholdPercent = 10)
    {
        var findings = new List<MetadataKeyFinding>();

        foreach (var (objectType, objects) in snapshots)
        {
            var totalCount = objects.Count;
            var keyToObjectIds = new Dictionary<string, List<string>>();

            foreach (var obj in objects)
            {
                foreach (var key in obj.Metadata.Keys)
                {
                    if (!keyToObjectIds.TryGetValue(key, out var ids))
                    {
                        ids = new List<string>();
                        keyToObjectIds[key] = ids;
                    }
                    ids.Add(obj.ObjectId);
                }
            }

            foreach (var (key, objectIds) in keyToObjectIds)
            {
                var withKeyCount = objectIds.Count;
                var usagePercent = totalCount == 0
                    ? 0
                    : (decimal)withKeyCount / totalCount * 100;

                findings.Add(new MetadataKeyFinding
                {
                    ObjectType = objectType,
                    Key = key,
                    TotalObjectCount = totalCount,
                    ObjectsWithKeyCount = withKeyCount,
                    UsagePercent = usagePercent,
                    IsUnderused = usagePercent < underusedThresholdPercent,
                    AffectedObjectIds = objectIds
                });
            }
        }

        return findings;
    }
}
