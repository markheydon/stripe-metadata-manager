using StripeMetadataManager.Application.Dtos;
using StripeMetadataManager.Application.Interfaces;
using StripeMetadataManager.Application.Stores;
using StripeMetadataManager.Domain.Entities;
using StripeMetadataManager.Domain.Enums;

namespace StripeMetadataManager.Application.Services;

public sealed class MetadataDeletionService : IMetadataDeletionService
{
  public const int ConfirmationTokenTtlMinutes = 15;
  public const int MaxRetryAttempts = 3;

  private readonly IStripeMetadataRepository _repository;
  private readonly IScanStateStore _scanStateStore;
  private readonly ScanResultCache _resultCache;
  private readonly Dictionary<Guid, DeletionConfirmation> _confirmations = new();
  private readonly Dictionary<Guid, DeletionJob> _jobs = new();
  private readonly Dictionary<Guid, DeletionProgress> _jobProgress = new();

  public MetadataDeletionService(
      IStripeMetadataRepository repository,
      IScanStateStore scanStateStore,
      ScanResultCache resultCache)
  {
    _repository = repository;
    _scanStateStore = scanStateStore;
    _resultCache = resultCache;
  }

  public DeletionPreviewDto PrepareDeletion(Guid scanId, string objectType, string key)
  {
    var detail = GetFindingFromScan(scanId, objectType, key);
    if (detail is null)
      throw new InvalidOperationException("Finding not found for the current scan.");

    if (detail.AffectedObjectIds.Length == 0)
      throw new InvalidOperationException("No objects are affected by this metadata key.");

    var token = Guid.NewGuid();
    _confirmations[token] = new DeletionConfirmation
    {
      Token = token,
      ScanId = scanId,
      ObjectType = Enum.Parse<StripeObjectType>(objectType),
      MetadataKey = key,
      TargetObjectIds = detail.AffectedObjectIds,
      CreatedAt = DateTime.UtcNow
    };

    return new DeletionPreviewDto
    {
      ObjectType = objectType,
      MetadataKey = key,
      AffectedCount = detail.AffectedObjectIds.Length,
      ConfirmationToken = token
    };
  }

  public DeletionPreviewDto? GetDeletionPreview(Guid confirmationToken)
  {
    if (!_confirmations.TryGetValue(confirmationToken, out var confirmation))
      return null;

    if (DateTime.UtcNow - confirmation.CreatedAt > TimeSpan.FromMinutes(ConfirmationTokenTtlMinutes))
    {
      _confirmations.Remove(confirmationToken);
      return null;
    }

    return new DeletionPreviewDto
    {
      ObjectType = confirmation.ObjectType.ToString(),
      MetadataKey = confirmation.MetadataKey,
      AffectedCount = confirmation.TargetObjectIds.Length,
      ConfirmationToken = confirmationToken
    };
  }

  public Task<Guid> ConfirmDeletionAsync(Guid confirmationToken, CancellationToken cancellationToken = default)
  {
    if (!_confirmations.TryGetValue(confirmationToken, out var confirmation))
      throw new InvalidOperationException("Invalid or expired confirmation token.");

    if (DateTime.UtcNow - confirmation.CreatedAt > TimeSpan.FromMinutes(ConfirmationTokenTtlMinutes))
    {
      _confirmations.Remove(confirmationToken);
      throw new InvalidOperationException("Confirmation token has expired. Please prepare deletion again.");
    }

    _confirmations.Remove(confirmationToken);

    var jobId = Guid.NewGuid();
    var job = new DeletionJob
    {
      JobId = jobId,
      ObjectType = confirmation.ObjectType,
      MetadataKey = confirmation.MetadataKey,
      TargetObjectIds = confirmation.TargetObjectIds,
      Status = DeletionJobStatus.Running,
      StartedAt = DateTime.UtcNow
    };

    _jobs[jobId] = job;
    _jobProgress[jobId] = new DeletionProgress
    {
      JobId = jobId,
      ProcessedCount = 0,
      TotalCount = confirmation.TargetObjectIds.Length,
      Status = DeletionJobStatus.Running
    };

    _ = Task.Run(async () => await RunDeletionAsync(jobId, confirmation, cancellationToken), cancellationToken);

    return Task.FromResult(jobId);
  }

  public DeletionProgressDto GetDeletionProgress(Guid jobId)
  {
    if (!_jobProgress.TryGetValue(jobId, out var progress))
      return new DeletionProgressDto
      {
        JobId = jobId,
        ProcessedCount = 0,
        TotalCount = 0,
        Status = DeletionJobStatus.Failed.ToString()
      };

    return new DeletionProgressDto
    {
      JobId = progress.JobId,
      ProcessedCount = progress.ProcessedCount,
      TotalCount = progress.TotalCount,
      Status = progress.Status.ToString()
    };
  }

  public DeletionResultDto? GetDeletionResult(Guid jobId)
  {
    if (!_jobs.TryGetValue(jobId, out var job))
      return null;

    if (job.Status is not DeletionJobStatus.Completed and not DeletionJobStatus.Failed)
      return null;

    var failures = job.Outcomes
        .Where(o => !o.Succeeded)
        .Select(o => new ObjectDeletionFailureDto
        {
          ObjectId = o.ObjectId,
          ObjectType = o.ObjectType.ToString(),
          ErrorMessage = o.ErrorMessage ?? "Unknown error"
        })
        .ToArray();

    return new DeletionResultDto
    {
      JobId = job.JobId,
      Status = job.Status.ToString(),
      SuccessCount = job.Outcomes.Count(o => o.Succeeded),
      FailureCount = failures.Length,
      Failures = failures
    };
  }

  private async Task RunDeletionAsync(Guid jobId, DeletionConfirmation confirmation, CancellationToken cancellationToken)
  {
    var outcomes = new List<ObjectDeletionOutcome>();
    var progress = _jobProgress[jobId];

    foreach (var objectId in confirmation.TargetObjectIds)
    {
      cancellationToken.ThrowIfCancellationRequested();

      var outcome = await DeleteWithRetryAsync(
          confirmation.ObjectType,
          objectId,
          confirmation.MetadataKey,
          cancellationToken);

      outcomes.Add(outcome);
      progress.ProcessedCount++;
    }

    var completedJob = new DeletionJob
    {
      JobId = jobId,
      ObjectType = confirmation.ObjectType,
      MetadataKey = confirmation.MetadataKey,
      TargetObjectIds = confirmation.TargetObjectIds,
      Status = DeletionJobStatus.Completed,
      StartedAt = _jobs[jobId].StartedAt,
      CompletedAt = DateTime.UtcNow,
      Outcomes = outcomes
    };

    _jobs[jobId] = completedJob;
    progress.Status = DeletionJobStatus.Completed;
  }

  private async Task<ObjectDeletionOutcome> DeleteWithRetryAsync(
      StripeObjectType objectType,
      string objectId,
      string metadataKey,
      CancellationToken cancellationToken)
  {
    var delay = TimeSpan.FromMilliseconds(200);

    for (var attempt = 1; attempt <= MaxRetryAttempts; attempt++)
    {
      try
      {
        var result = await _repository.UpdateMetadataRemoveKeyAsync(
            objectType, objectId, metadataKey, cancellationToken);

        if (result.Succeeded)
        {
          return new ObjectDeletionOutcome
          {
            ObjectId = objectId,
            ObjectType = objectType,
            Succeeded = true
          };
        }

        if (attempt == MaxRetryAttempts)
        {
          return new ObjectDeletionOutcome
          {
            ObjectId = objectId,
            ObjectType = objectType,
            Succeeded = false,
            ErrorMessage = result.ErrorMessage ?? "Update failed"
          };
        }
      }
      catch (Exception) when (attempt < MaxRetryAttempts)
      {
        await Task.Delay(delay, cancellationToken);
        delay = TimeSpan.FromMilliseconds(delay.TotalMilliseconds * 2);
      }
      catch (Exception ex)
      {
        return new ObjectDeletionOutcome
        {
          ObjectId = objectId,
          ObjectType = objectType,
          Succeeded = false,
          ErrorMessage = SanitizeError(ex.Message)
        };
      }
    }

    return new ObjectDeletionOutcome
    {
      ObjectId = objectId,
      ObjectType = objectType,
      Succeeded = false,
      ErrorMessage = "Deletion failed after retries"
    };
  }

  private MetadataKeyFindingDetailDto? GetFindingFromScan(Guid scanId, string objectType, string key)
  {
    var result = _resultCache.Get(scanId)
        ?? (_scanStateStore.ScanResult?.ScanId == scanId ? _scanStateStore.ScanResult : null);
    if (result is null || result.Status is not ScanStatus.Completed and not ScanStatus.Failed)
      return null;

    if (!Enum.TryParse<StripeObjectType>(objectType, ignoreCase: true, out var parsedType))
      return null;

    var finding = result.Findings.FirstOrDefault(f =>
        f.ObjectType == parsedType && f.Key.Equals(key, StringComparison.Ordinal));

    if (finding is null)
      return null;

    return new MetadataKeyFindingDetailDto
    {
      ObjectType = finding.ObjectType.ToString(),
      Key = finding.Key,
      TotalObjectCount = finding.TotalObjectCount,
      ObjectsWithKeyCount = finding.ObjectsWithKeyCount,
      UsagePercent = finding.UsagePercent,
      IsUnderused = finding.IsUnderused,
      AffectedObjectIds = finding.AffectedObjectIds.ToArray()
    };
  }

  private static string SanitizeError(string message)
  {
    if (message.Contains("rk_", StringComparison.Ordinal) || message.Contains("sk_", StringComparison.Ordinal))
      return "A Stripe API error occurred during deletion.";

    return message;
  }

  private sealed class DeletionConfirmation
  {
    public required Guid Token { get; init; }
    public Guid ScanId { get; init; }
    public StripeObjectType ObjectType { get; init; }
    public required string MetadataKey { get; init; }
    public required string[] TargetObjectIds { get; init; }
    public DateTime CreatedAt { get; init; }
  }
}
