using Microsoft.AspNetCore.DataProtection;
using StripeMetadataManager.Application.Stores;
using StripeMetadataManager.Domain.Entities;

namespace StripeMetadataManager.Infrastructure.Security;

public sealed class ProtectedSessionCredentialStore : ISessionCredentialStore
{
    private readonly IDataProtector _protector;
    private readonly SessionContext _sessionContext;
    private readonly SessionStateRegistry _registry;

    public ProtectedSessionCredentialStore(
        IDataProtectionProvider dataProtectionProvider,
        SessionContext sessionContext,
        SessionStateRegistry registry)
    {
        _protector = dataProtectionProvider.CreateProtector("StripeMetadataManager.ApiKey");
        _sessionContext = sessionContext;
        _registry = registry;
    }

    private CredentialState Credentials =>
        _registry.GetOrCreate(_sessionContext.SessionId).Credentials;

    public bool HasCredentials =>
        Credentials.PlainApiKey is not null || Credentials.ProtectedApiKey is not null;

    public StripeAccountContext? AccountContext
    {
        get => Credentials.AccountContext;
        set => Credentials.AccountContext = value;
    }

    public void SetApiKey(string apiKey)
    {
        Credentials.ProtectedApiKey = _protector.Protect(apiKey);
        Credentials.PlainApiKey = null;
    }

    public string? GetApiKey()
    {
        if (Credentials.PlainApiKey is not null)
            return Credentials.PlainApiKey;

        if (Credentials.ProtectedApiKey is null)
            return null;

        return _protector.Unprotect(Credentials.ProtectedApiKey);
    }

    public void Clear()
    {
        Credentials.PlainApiKey = null;
        Credentials.ProtectedApiKey = null;
        Credentials.AccountContext = null;
    }
}
