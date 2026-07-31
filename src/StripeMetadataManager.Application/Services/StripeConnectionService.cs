using StripeMetadataManager.Application.Dtos;
using StripeMetadataManager.Application.Interfaces;
using StripeMetadataManager.Application.Stores;

namespace StripeMetadataManager.Application.Services;

public sealed class StripeConnectionService : IStripeConnectionService
{
    private readonly ISessionCredentialStore _credentialStore;
    private readonly IStripeMetadataRepository _repository;
    private readonly IScanStateStore _scanStateStore;
    private readonly ScanResultCache _resultCache;
    private readonly SessionContext _sessionContext;
    private readonly SessionStateRegistry _registry;

    public StripeConnectionService(
        ISessionCredentialStore credentialStore,
        IStripeMetadataRepository repository,
        IScanStateStore scanStateStore,
        ScanResultCache resultCache,
        SessionContext sessionContext,
        SessionStateRegistry registry)
    {
        _credentialStore = credentialStore;
        _repository = repository;
        _scanStateStore = scanStateStore;
        _resultCache = resultCache;
        _sessionContext = sessionContext;
        _registry = registry;
    }

    public bool IsConnected => _credentialStore.HasCredentials && _credentialStore.AccountContext is not null;

    public async Task<ConnectionResult> ConnectAsync(string apiKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return new ConnectionResult
            {
                Succeeded = false,
                ErrorMessage = "API key is required."
            };
        }

        if (!apiKey.StartsWith("rk_", StringComparison.Ordinal) && !apiKey.StartsWith("sk_", StringComparison.Ordinal))
        {
            return new ConnectionResult
            {
                Succeeded = false,
                ErrorMessage = "API key must be a restricted (rk_) or secret (sk_) key."
            };
        }

        try
        {
            _credentialStore.SetApiKey(apiKey.Trim());
            var context = await _repository.ValidateCredentialsAsync(cancellationToken);
            _credentialStore.AccountContext = context;

            return new ConnectionResult
            {
                Succeeded = true,
                AccountId = context.AccountId,
                LiveMode = context.LiveMode
            };
        }
        catch (Exception ex)
        {
            _credentialStore.Clear();
            return new ConnectionResult
            {
                Succeeded = false,
                ErrorMessage = SanitizeError(ex.Message)
            };
        }
    }

    public void Disconnect()
    {
        _credentialStore.Clear();
        _scanStateStore.Clear();
        _resultCache.Clear();
        _registry.TryRemove(_sessionContext.SessionId);
    }

    private static string SanitizeError(string message)
    {
        if (message.Contains("rk_", StringComparison.Ordinal) || message.Contains("sk_", StringComparison.Ordinal))
            return "Authentication failed. Check your API key and permissions.";

        return message;
    }
}
