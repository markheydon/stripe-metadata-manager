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
        var repository = Substitute.For<IStripeMetadataRepository>();
        var scanResult = CreateScanResult(isUnderused: true);
        var (service, _, _, _, _) = TestServiceFactory.CreateDeletionService(repository, scanResult);

        var preview = service.PrepareDeletion(scanResult.ScanId, "Customer", "legacy_id");
        Assert.Equal(2, preview.AffectedCount);
        Assert.NotEqual(Guid.Empty, preview.ConfirmationToken);
    }

    [Fact]
    public void PrepareDeletion_rejects_non_underused_key()
    {
        var repository = Substitute.For<IStripeMetadataRepository>();
        var scanResult = CreateScanResult(isUnderused: false);
        var (service, _, _, _, _) = TestServiceFactory.CreateDeletionService(repository, scanResult);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            service.PrepareDeletion(scanResult.ScanId, "Customer", "legacy_id"));
        Assert.Contains("underused", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void GetDeletionPreview_returns_null_for_expired_token()
    {
        var repository = Substitute.For<IStripeMetadataRepository>();
        var scanResult = CreateScanResult(isUnderused: true);
        var (service, _, _, registry, session) = TestServiceFactory.CreateDeletionService(repository, scanResult);

        var preview = service.PrepareDeletion(scanResult.ScanId, "Customer", "legacy_id");
        var token = preview.ConfirmationToken;
        var confirmation = registry.GetOrCreate(session.SessionId).Confirmations[token];
        registry.GetOrCreate(session.SessionId).Confirmations[token] = new DeletionConfirmationState
        {
            Token = confirmation.Token,
            ScanId = confirmation.ScanId,
            ObjectType = confirmation.ObjectType,
            MetadataKey = confirmation.MetadataKey,
            TargetObjectIds = confirmation.TargetObjectIds,
            CreatedAt = DateTime.UtcNow.AddMinutes(-(MetadataDeletionService.ConfirmationTokenTtlMinutes + 1))
        };

        Assert.Null(service.GetDeletionPreview(token));
    }

    [Fact]
    public async Task ConfirmDeletion_reports_success()
    {
        var repository = Substitute.For<IStripeMetadataRepository>();
        var scanResult = CreateScanResult(isUnderused: true);
        var (service, _, _, _, _) = TestServiceFactory.CreateDeletionService(repository, scanResult);

        repository.UpdateMetadataRemoveKeyAsync(
            StripeObjectType.Customer, Arg.Any<string>(), "legacy_id", Arg.Any<CancellationToken>())
            .Returns(new StripeUpdateResult { Succeeded = true });

        var preview = service.PrepareDeletion(scanResult.ScanId, "Customer", "legacy_id");
        var jobId = await service.ConfirmDeletionAsync(preview.ConfirmationToken, TestContext.Current.CancellationToken);

        await WaitForDeletionCompletion(service, jobId);
        var result = service.GetDeletionResult(jobId);
        Assert.NotNull(result);
        Assert.Equal(2, result!.SuccessCount);
        Assert.Equal(0, result.FailureCount);
        Assert.Equal("Completed", result.Status);
    }

    [Fact]
    public async Task ConfirmDeletion_reports_partial_failure()
    {
        var repository = Substitute.For<IStripeMetadataRepository>();
        var scanResult = CreateScanResult(isUnderused: true);
        var (service, _, _, _, _) = TestServiceFactory.CreateDeletionService(repository, scanResult);

        repository.UpdateMetadataRemoveKeyAsync(
            StripeObjectType.Customer, "cus_1", "legacy_id", Arg.Any<CancellationToken>())
            .Returns(new StripeUpdateResult { Succeeded = true });
        repository.UpdateMetadataRemoveKeyAsync(
            StripeObjectType.Customer, "cus_2", "legacy_id", Arg.Any<CancellationToken>())
            .Returns(new StripeUpdateResult { Succeeded = false, ErrorMessage = "Permission denied" });

        var preview = service.PrepareDeletion(scanResult.ScanId, "Customer", "legacy_id");
        var jobId = await service.ConfirmDeletionAsync(preview.ConfirmationToken, TestContext.Current.CancellationToken);

        await WaitForDeletionCompletion(service, jobId);
        var result = service.GetDeletionResult(jobId);
        Assert.NotNull(result);
        Assert.Equal(1, result!.SuccessCount);
        Assert.Equal(1, result.FailureCount);
        Assert.Equal("Completed", result.Status);
    }

    [Fact]
    public async Task ConfirmDeletion_marks_job_failed_when_all_objects_fail()
    {
        var repository = Substitute.For<IStripeMetadataRepository>();
        var scanResult = CreateScanResult(isUnderused: true);
        var (service, _, _, _, _) = TestServiceFactory.CreateDeletionService(repository, scanResult);

        repository.UpdateMetadataRemoveKeyAsync(
            StripeObjectType.Customer, Arg.Any<string>(), "legacy_id", Arg.Any<CancellationToken>())
            .Returns(new StripeUpdateResult { Succeeded = false, ErrorMessage = "Permission denied" });

        var preview = service.PrepareDeletion(scanResult.ScanId, "Customer", "legacy_id");
        var jobId = await service.ConfirmDeletionAsync(preview.ConfirmationToken, TestContext.Current.CancellationToken);

        await WaitForDeletionCompletion(service, jobId);
        var result = service.GetDeletionResult(jobId);
        Assert.NotNull(result);
        Assert.Equal(0, result!.SuccessCount);
        Assert.Equal(2, result.FailureCount);
        Assert.Equal("Failed", result.Status);
    }

    [Fact]
    public void GetDeletionProgress_returns_not_found_for_unknown_job()
    {
        var repository = Substitute.For<IStripeMetadataRepository>();
        var scanResult = CreateScanResult(isUnderused: true);
        var (service, _, _, _, _) = TestServiceFactory.CreateDeletionService(repository, scanResult);

        var progress = service.GetDeletionProgress(Guid.NewGuid());
        Assert.Equal("NotFound", progress.Status);
    }

    [Fact]
    public void PrepareDeletion_finds_encoded_metadata_key()
    {
        var repository = Substitute.For<IStripeMetadataRepository>();
        var scanResult = CreateScanResult(isUnderused: true, key: "legacy/id");
        var (service, _, _, _, _) = TestServiceFactory.CreateDeletionService(repository, scanResult);

        var preview = service.PrepareDeletion(scanResult.ScanId, "Customer", "legacy/id");
        Assert.Equal(2, preview.AffectedCount);
    }

    private static MetadataScanResult CreateScanResult(bool isUnderused, string key = "legacy_id")
    {
        return new MetadataScanResult
        {
            ScanId = Guid.NewGuid(),
            StartedAt = DateTime.UtcNow,
            CompletedAt = DateTime.UtcNow,
            Status = ScanStatus.Completed,
            Findings =
            [
                new MetadataKeyFinding
                {
                    ObjectType = StripeObjectType.Customer,
                    Key = key,
                    TotalObjectCount = 10,
                    ObjectsWithKeyCount = 2,
                    UsagePercent = isUnderused ? 5 : 20,
                    IsUnderused = isUnderused,
                    AffectedObjectIds = ["cus_1", "cus_2"]
                }
            ],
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
