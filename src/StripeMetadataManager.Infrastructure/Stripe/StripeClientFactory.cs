using Stripe;
using StripeMetadataManager.Application.Stores;

namespace StripeMetadataManager.Infrastructure.Stripe;

public sealed class StripeClientFactory
{
    private readonly ISessionCredentialStore _credentialStore;

    public StripeClientFactory(ISessionCredentialStore credentialStore)
    {
        _credentialStore = credentialStore;
    }

    public StripeClient CreateClient()
    {
        var apiKey = _credentialStore.GetApiKey();
        if (string.IsNullOrEmpty(apiKey))
            throw new InvalidOperationException("No Stripe API key configured for this session.");

        return new StripeClient(apiKey);
    }
}
