using System.Collections.Concurrent;
using StripeMetadataManager.Domain.Entities;

namespace StripeMetadataManager.Application.Stores;

/// <summary>
/// Retains completed scan results by ID so they remain available across Blazor circuits and page navigations.
/// </summary>
public sealed class ScanResultCache
{
    private readonly ConcurrentDictionary<Guid, MetadataScanResult> _results = new();

    public void Save(MetadataScanResult result) => _results[result.ScanId] = result;

    public MetadataScanResult? Get(Guid scanId) =>
        _results.TryGetValue(scanId, out var result) ? result : null;

    public void Clear() => _results.Clear();
}
