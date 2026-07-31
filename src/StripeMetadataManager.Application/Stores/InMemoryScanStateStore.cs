using StripeMetadataManager.Domain.Entities;
using StripeMetadataManager.Domain.Enums;

namespace StripeMetadataManager.Application.Stores;

public sealed class InMemoryScanStateStore : IScanStateStore
{
    private readonly SessionContext _sessionContext;
    private readonly SessionStateRegistry _registry;

    public InMemoryScanStateStore(SessionContext sessionContext, SessionStateRegistry registry)
    {
        _sessionContext = sessionContext;
        _registry = registry;
    }

    private SessionState State => _registry.GetOrCreate(_sessionContext.SessionId);

    public Guid? CurrentScanId
    {
        get => State.CurrentScanId;
        set => State.CurrentScanId = value;
    }

    public ScanProgress Progress => State.Progress;

    public MetadataScanResult? ScanResult
    {
        get => State.ScanResult;
        set => State.ScanResult = value;
    }

    public void Clear()
    {
        var state = State;
        state.CurrentScanId = null;
        state.ScanResult = null;
        state.Progress.Status = ScanStatus.NotStarted;
        state.Progress.CurrentObjectType = null;
        state.Progress.ProcessedObjectCount = 0;
        state.Progress.CompletedObjectTypes = 0;
        state.Progress.TotalObjectTypes = 0;
        state.Progress.LastUpdatedAt = DateTime.UtcNow;
        state.ResultCache.Clear();
        state.Confirmations.Clear();
        state.Jobs.Clear();
        state.JobProgress.Clear();
    }
}
