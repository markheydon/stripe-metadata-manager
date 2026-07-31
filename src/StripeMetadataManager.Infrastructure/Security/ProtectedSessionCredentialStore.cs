using Microsoft.AspNetCore.DataProtection;
using StripeMetadataManager.Application.Stores;
using StripeMetadataManager.Domain.Entities;

namespace StripeMetadataManager.Infrastructure.Security;

public sealed class ProtectedSessionCredentialStore : ISessionCredentialStore
{
    private readonly IDataProtector _protector;
    private string? _protectedApiKey;
    private string? _plainApiKey;

    public ProtectedSessionCredentialStore(IDataProtectionProvider dataProtectionProvider)
    {
        _protector = dataProtectionProvider.CreateProtector("StripeMetadataManager.ApiKey");
    }

    public bool HasCredentials => _plainApiKey is not null || _protectedApiKey is not null;

    public StripeAccountContext? AccountContext { get; set; }

    public void SetApiKey(string apiKey)
    {
        _plainApiKey = apiKey;
        _protectedApiKey = _protector.Protect(apiKey);
        _plainApiKey = null;
    }

    public string? GetApiKey()
    {
        if (_plainApiKey is not null)
            return _plainApiKey;

        if (_protectedApiKey is null)
            return null;

        return _protector.Unprotect(_protectedApiKey);
    }

    public void Clear()
    {
        _plainApiKey = null;
        _protectedApiKey = null;
        AccountContext = null;
    }
}
