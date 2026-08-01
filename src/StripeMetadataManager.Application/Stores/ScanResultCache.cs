using StripeMetadataManager.Domain.Entities;

namespace StripeMetadataManager.Application.Stores;

/// <summary>
/// Retains completed scan results by ID within the current session.
/// </summary>
public sealed class ScanResultCache
{
    private readonly SessionContext _sessionContext;
    private readonly SessionStateRegistry _registry;

    public ScanResultCache(SessionContext sessionContext, SessionStateRegistry registry)
    {
        _sessionContext = sessionContext;
        _registry = registry;
    }

    private SessionState State => _registry.GetOrCreate(_sessionContext.SessionId);

    public void Save(MetadataScanResult result) => State.ResultCache[result.ScanId] = result;

    public MetadataScanResult? Get(Guid scanId) =>
        State.ResultCache.TryGetValue(scanId, out var result) ? result : null;

    public void Clear() => State.ResultCache.Clear();
}
