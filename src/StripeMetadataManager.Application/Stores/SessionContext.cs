namespace StripeMetadataManager.Application.Stores;

/// <summary>
/// Identifies the current Blazor circuit / user session for isolating in-memory state.
/// </summary>
public sealed class SessionContext
{
    public SessionContext()
    {
        SessionId = AmbientSessionScope.SessionId ?? Guid.NewGuid();
    }

    public Guid SessionId { get; }
}
