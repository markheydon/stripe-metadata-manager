using Microsoft.Extensions.DependencyInjection;
using StripeMetadataManager.Application.Interfaces;
using StripeMetadataManager.Application.Services;
using StripeMetadataManager.Application.Stores;
using StripeMetadataManager.Domain.Interfaces;

namespace StripeMetadataManager.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<SessionStateRegistry>();
        services.AddScoped<SessionContext>();
        services.AddScoped<ScanResultCache>();
        services.AddScoped<IScanStateStore, InMemoryScanStateStore>();
        services.AddScoped<IMetadataUsageAnalyzer, MetadataUsageAnalyzer>();
        services.AddScoped<IStripeConnectionService, StripeConnectionService>();
        services.AddScoped<IMetadataScanService, MetadataScanService>();
        services.AddScoped<IMetadataDeletionService, MetadataDeletionService>();

        return services;
    }
}
