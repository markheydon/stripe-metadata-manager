using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using StripeMetadataManager.Application.Interfaces;
using StripeMetadataManager.Application.Stores;
using StripeMetadataManager.Infrastructure.Security;
using StripeMetadataManager.Infrastructure.Stripe;

namespace StripeMetadataManager.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddDataProtection();
        services.AddScoped<ISessionCredentialStore, ProtectedSessionCredentialStore>();
        services.AddScoped<StripeClientFactory>();
        services.AddScoped<IStripeMetadataRepository, StripeMetadataRepository>();

        return services;
    }
}
