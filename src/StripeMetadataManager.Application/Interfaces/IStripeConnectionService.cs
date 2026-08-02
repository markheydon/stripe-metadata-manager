using StripeMetadataManager.Application.Dtos;

namespace StripeMetadataManager.Application.Interfaces;

public interface IStripeConnectionService
{
    bool IsConnected { get; }
    Task<ConnectionResult> ConnectAsync(string apiKey, CancellationToken cancellationToken = default);
    void Disconnect();
}
