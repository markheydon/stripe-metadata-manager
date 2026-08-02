using Microsoft.AspNetCore.Components.Server.Circuits;
using StripeMetadataManager.Application.Stores;

namespace StripeMetadataManager.Web;

/// <summary>
/// Cleans up per-circuit session state when a Blazor Server circuit disconnects.
/// </summary>
public sealed class CircuitDisconnectHandler : CircuitHandler
{
    private readonly SessionStateRegistry _registry;
    private readonly SessionContext _sessionContext;

    public CircuitDisconnectHandler(SessionStateRegistry registry, SessionContext sessionContext)
    {
        _registry = registry;
        _sessionContext = sessionContext;
    }

    public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        _registry.TryRemove(_sessionContext.SessionId);
        return Task.CompletedTask;
    }
}
