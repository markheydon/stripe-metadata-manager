using System.Collections.Concurrent;

namespace StripeMetadataManager.Application.Stores;

public sealed class SessionStateRegistry
{
    private readonly ConcurrentDictionary<Guid, SessionState> _sessions = new();

    public SessionState GetOrCreate(Guid sessionId) =>
        _sessions.GetOrAdd(sessionId, _ => new SessionState());

    public bool TryRemove(Guid sessionId) =>
        _sessions.TryRemove(sessionId, out _);
}
