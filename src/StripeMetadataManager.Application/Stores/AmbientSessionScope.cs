namespace StripeMetadataManager.Application.Stores;

/// <summary>
/// Propagates the active session id to child DI scopes created for background work.
/// </summary>
public static class AmbientSessionScope
{
    private static readonly AsyncLocal<Guid?> Current = new();

    public static Guid? SessionId => Current.Value;

    public static IDisposable Begin(Guid sessionId) => new Scope(sessionId);

    private sealed class Scope : IDisposable
    {
        private readonly Guid? _previous;

        public Scope(Guid sessionId)
        {
            _previous = Current.Value;
            Current.Value = sessionId;
        }

        public void Dispose() => Current.Value = _previous;
    }
}
