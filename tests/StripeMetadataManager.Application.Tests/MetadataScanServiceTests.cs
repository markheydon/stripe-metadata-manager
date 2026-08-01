using NSubstitute;
using StripeMetadataManager.Application.Dtos;
using StripeMetadataManager.Application.Interfaces;
using StripeMetadataManager.Application.Services;
using StripeMetadataManager.Application.Stores;
using StripeMetadataManager.Domain.Entities;
using StripeMetadataManager.Domain.Enums;

namespace StripeMetadataManager.Application.Tests;

public class MetadataScanServiceTests
{
    [Fact]
    public async Task GetScanResult_reads_from_cache_after_scoped_store_cleared()
    {
        var repository = Substitute.For<IStripeMetadataRepository>();
        repository.ListObjectsAsync(StripeObjectType.Customer, Arg.Any<CancellationToken>())
            .Returns(CreateCustomerSnapshots(20, 1, "legacy"));
        repository.ListObjectsAsync(Arg.Is<StripeObjectType>(t => t != StripeObjectType.Customer), Arg.Any<CancellationToken>())
            .Returns(EmptyAsyncEnumerable());

        var (service, store, _, _) = TestServiceFactory.CreateScanService(repository);

        var scanId = await service.StartScanAsync(TestContext.Current.CancellationToken);
        await WaitForScanCompletion(service, scanId);

        store.ScanResult = null;
        store.CurrentScanId = null;

        var result = service.GetScanResult(scanId);
        Assert.NotNull(result);
        Assert.Equal("Completed", result!.Status);
    }

    [Fact]
    public async Task StartScan_completes_with_findings_from_repository()
    {
        var repository = Substitute.For<IStripeMetadataRepository>();
        repository.ListObjectsAsync(StripeObjectType.Customer, Arg.Any<CancellationToken>())
            .Returns(CreateCustomerSnapshots(20, 1, "legacy"));
        repository.ListObjectsAsync(Arg.Is<StripeObjectType>(t => t != StripeObjectType.Customer), Arg.Any<CancellationToken>())
            .Returns(EmptyAsyncEnumerable());

        var (service, _, _, _) = TestServiceFactory.CreateScanService(repository);

        var scanId = await service.StartScanAsync(TestContext.Current.CancellationToken);
        await WaitForScanCompletion(service, scanId);

        var result = service.GetScanResult(scanId);
        Assert.NotNull(result);
        Assert.Equal("Completed", result!.Status);
        Assert.Contains(result.Findings, f => f.Key == "legacy" && f.IsUnderused);
    }

    private static async IAsyncEnumerable<StripeObjectSnapshot> CreateCustomerSnapshots(int total, int withKey, string key)
    {
        for (var i = 0; i < total; i++)
        {
            var metadata = i < withKey
                ? new Dictionary<string, string> { { key, "x" } }
                : new Dictionary<string, string>();
            yield return new StripeObjectSnapshot
            {
                ObjectType = StripeObjectType.Customer,
                ObjectId = $"cus_{i}",
                Metadata = metadata
            };
        }
        await Task.CompletedTask;
    }

    private static async IAsyncEnumerable<StripeObjectSnapshot> EmptyAsyncEnumerable()
    {
        await Task.CompletedTask;
        yield break;
    }

    private static async Task WaitForScanCompletion(IMetadataScanService service, Guid scanId)
    {
        for (var i = 0; i < 50; i++)
        {
            var progress = service.GetScanProgress();
            if (progress.Status is "Completed" or "Failed")
                return;
            await Task.Delay(100);
        }
        throw new TimeoutException("Scan did not complete");
    }
}
