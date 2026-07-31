using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using StripeMetadataManager.Application.Interfaces;
using StripeMetadataManager.Application.Services;
using StripeMetadataManager.Application.Stores;
using StripeMetadataManager.Domain.Entities;
using StripeMetadataManager.Domain.Interfaces;

namespace StripeMetadataManager.Application.Tests;

internal static class TestServiceFactory
{
    public static (MetadataScanService ScanService, InMemoryScanStateStore Store, ScanResultCache Cache, SessionContext Session)
        CreateScanService(IStripeMetadataRepository repository, IStripeConnectionService? connection = null)
    {
        var registry = new SessionStateRegistry();
        var session = new SessionContext();
        var store = new InMemoryScanStateStore(session, registry);
        var cache = new ScanResultCache(session, registry);
        var analyzer = new MetadataUsageAnalyzer();

        connection ??= Substitute.For<IStripeConnectionService>();
        connection.IsConnected.Returns(true);

        var services = new ServiceCollection();
        services.AddSingleton(registry);
        services.AddSingleton(session);
        services.AddSingleton(repository);
        services.AddSingleton<IMetadataUsageAnalyzer>(analyzer);
        services.AddSingleton<ScanResultCache>(cache);
        var provider = services.BuildServiceProvider();
        var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        var scanService = new MetadataScanService(
            scopeFactory, connection, store, session, registry);

        return (scanService, store, cache, session);
    }

    public static (MetadataDeletionService DeletionService, InMemoryScanStateStore Store, ScanResultCache Cache, SessionStateRegistry Registry, SessionContext Session)
        CreateDeletionService(IStripeMetadataRepository repository, MetadataScanResult scanResult)
    {
        var registry = new SessionStateRegistry();
        var session = new SessionContext();
        var store = new InMemoryScanStateStore(session, registry);
        var cache = new ScanResultCache(session, registry);
        store.ScanResult = scanResult;
        cache.Save(scanResult);

        var services = new ServiceCollection();
        services.AddSingleton(registry);
        services.AddSingleton(session);
        services.AddSingleton(repository);
        var provider = services.BuildServiceProvider();
        var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        var deletionService = new MetadataDeletionService(scopeFactory, session, registry);
        return (deletionService, store, cache, registry, session);
    }
}
