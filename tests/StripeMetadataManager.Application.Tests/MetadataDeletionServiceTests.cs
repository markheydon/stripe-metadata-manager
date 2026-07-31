using NSubstitute;
using StripeMetadataManager.Application.Dtos;
using StripeMetadataManager.Application.Interfaces;
using StripeMetadataManager.Application.Services;
using StripeMetadataManager.Application.Stores;
using StripeMetadataManager.Domain.Entities;
using StripeMetadataManager.Domain.Enums;

namespace StripeMetadataManager.Application.Tests;

public class MetadataDeletionServiceTests
{
    [Fact]
    public void PrepareDeletion_returns_preview_with_token()
    {
        var (store, cache) = CreateStoresWithScanResult();

        var repository = Substitute.For<IStripeMetadataRepository>();
        var service = new MetadataDeletionService(repository, store, cache);

        var preview = service.PrepareDeletion(store.ScanResult!.ScanId, "Customer", "legacy_id");
        Assert.Equal(2, preview.AffectedCount);
        Assert.NotEqual(Guid.Empty, preview.ConfirmationToken);
    }

    [Fact]
    public async Task ConfirmDeletion_reports_success()
    {
        var (store, cache) = CreateStoresWithScanResult();

        var repository = Substitute.For<IStripeMetadataRepository>();
        repository.UpdateMetadataRemoveKeyAsync(
            StripeObjectType.Customer, Arg.Any<string>(), "legacy_id", Arg.Any<CancellationToken>())
            .Returns(new StripeUpdateResult { Succeeded = true });

        var service = new MetadataDeletionService(repository, store, cache);
        var preview = service.PrepareDeletion(store.ScanResult!.ScanId, "Customer", "legacy_id");
        var jobId = await service.ConfirmDeletionAsync(preview.ConfirmationToken);

        await WaitForDeletionCompletion(service, jobId);
        var result = service.GetDeletionResult(jobId);
        Assert.NotNull(result);
        Assert.Equal(2, result!.SuccessCount);
        Assert.Equal(0, result.FailureCount);
    }

    [Fact]
    public async Task ConfirmDeletion_reports_partial_failure()
    {
        var (store, cache) = CreateStoresWithScanResult();

        var repository = Substitute.For<IStripeMetadataRepository>();
        repository.UpdateMetadataRemoveKeyAsync(
            StripeObjectType.Customer, "cus_1", "legacy_id", Arg.Any<CancellationToken>())
            .Returns(new StripeUpdateResult { Succeeded = true });
        repository.UpdateMetadataRemoveKeyAsync(
            StripeObjectType.Customer, "cus_2", "legacy_id", Arg.Any<CancellationToken>())
            .Returns(new StripeUpdateResult { Succeeded = false, ErrorMessage = "Permission denied" });

        var service = new MetadataDeletionService(repository, store, cache);
        var preview = service.PrepareDeletion(store.ScanResult!.ScanId, "Customer", "legacy_id");
        var jobId = await service.ConfirmDeletionAsync(preview.ConfirmationToken);

        await WaitForDeletionCompletion(service, jobId);
        var result = service.GetDeletionResult(jobId);
        Assert.NotNull(result);
        Assert.Equal(1, result!.SuccessCount);
        Assert.Equal(1, result.FailureCount);
    }

    private static (InMemoryScanStateStore Store, ScanResultCache Cache) CreateStoresWithScanResult()
    {
        var store = new InMemoryScanStateStore();
        var cache = new ScanResultCache();
        var scanResult = CreateScanResult();
        store.ScanResult = scanResult;
        cache.Save(scanResult);
        return (store, cache);
    }

    private static MetadataScanResult CreateScanResult()
    {
        return new MetadataScanResult
        {
            ScanId = Guid.NewGuid(),
            StartedAt = DateTime.UtcNow,
            CompletedAt = DateTime.UtcNow,
            Status = ScanStatus.Completed,
            Findings = new List<MetadataKeyFinding>
            {
                new()
                {
                    ObjectType = StripeObjectType.Customer,
                    Key = "legacy_id",
                    TotalObjectCount = 10,
                    ObjectsWithKeyCount = 2,
                    UsagePercent = 20,
                    IsUnderused = false,
                    AffectedObjectIds = ["cus_1", "cus_2"]
                }
            },
            ObjectTypeTotals = new Dictionary<StripeObjectType, int> { [StripeObjectType.Customer] = 10 },
            Errors = []
        };
    }

    private static async Task WaitForDeletionCompletion(IMetadataDeletionService service, Guid jobId)
    {
        for (var i = 0; i < 50; i++)
        {
            var progress = service.GetDeletionProgress(jobId);
            if (progress.Status is "Completed" or "Failed")
                return;
            await Task.Delay(100);
        }
        throw new TimeoutException("Deletion did not complete");
    }
}
