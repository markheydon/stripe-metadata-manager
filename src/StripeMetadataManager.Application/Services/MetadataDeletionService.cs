using Microsoft.Extensions.DependencyInjection;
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

  private readonly IServiceScopeFactory _scopeFactory;
  private readonly SessionContext _sessionContext;
  private readonly SessionStateRegistry _registry;

  public MetadataDeletionService(
      IServiceScopeFactory scopeFactory,
      SessionContext sessionContext,
      SessionStateRegistry registry)
  {
    _scopeFactory = scopeFactory;
    _sessionContext = sessionContext;
    _registry = registry;
  }

  private SessionState State => _registry.GetOrCreate(_sessionContext.SessionId);

  public DeletionPreviewDto PrepareDeletion(Guid scanId, string objectType, string key)
  {
    var detail = GetFindingFromScan(scanId, objectType, key);
    if (detail is null)
      throw new InvalidOperationException("Finding not found for the current scan.");

    if (!detail.IsUnderused)
      throw new InvalidOperationException("Only underused metadata keys can be deleted.");

    if (detail.AffectedObjectIds.Length == 0)
      throw new InvalidOperationException("No objects are affected by this metadata key.");

    if (!Enum.TryParse<StripeObjectType>(objectType, ignoreCase: true, out var parsedType))
      throw new InvalidOperationException("Invalid object type.");

    var token = Guid.NewGuid();
    State.Confirmations[token] = new DeletionConfirmationState
    {
      Token = token,
      ScanId = scanId,
      ObjectType = parsedType,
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
    if (!State.Confirmations.TryGetValue(confirmationToken, out var confirmation))
      return null;

    if (DateTime.UtcNow - confirmation.CreatedAt > TimeSpan.FromMinutes(ConfirmationTokenTtlMinutes))
    {
      State.Confirmations.Remove(confirmationToken);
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
    if (!State.Confirmations.TryGetValue(confirmationToken, out var confirmation))
      throw new InvalidOperationException("Invalid or expired confirmation token.");

    if (DateTime.UtcNow - confirmation.CreatedAt > TimeSpan.FromMinutes(ConfirmationTokenTtlMinutes))
    {
      State.Confirmations.Remove(confirmationToken);
      throw new InvalidOperationException("Confirmation token has expired. Please prepare deletion again.");
    }

    State.Confirmations.Remove(confirmationToken);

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

    State.Jobs[jobId] = job;
    State.JobProgress[jobId] = new DeletionProgress
    {
      JobId = jobId,
      ProcessedCount = 0,
      TotalCount = confirmation.TargetObjectIds.Length,
      Status = DeletionJobStatus.Running
    };

    var sessionId = _sessionContext.SessionId;
    _ = Task.Run(async () =>
    {
      using var ambient = AmbientSessionScope.Begin(sessionId);
      await using var scope = _scopeFactory.CreateAsyncScope();
      var repository = scope.ServiceProvider.GetRequiredService<IStripeMetadataRepository>();
      await RunDeletionAsync(sessionId, jobId, confirmation, repository, CancellationToken.None);
    }, CancellationToken.None);

    return Task.FromResult(jobId);
  }

  public DeletionProgressDto GetDeletionProgress(Guid jobId)
  {
    if (!State.JobProgress.TryGetValue(jobId, out var progress))
      return new DeletionProgressDto
      {
        JobId = jobId,
        ProcessedCount = 0,
        TotalCount = 0,
        Status = "NotFound"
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
    if (!State.Jobs.TryGetValue(jobId, out var job))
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

  private async Task RunDeletionAsync(
      Guid sessionId,
      Guid jobId,
      DeletionConfirmationState confirmation,
      IStripeMetadataRepository repository,
      CancellationToken cancellationToken)
  {
    var state = _registry.GetOrCreate(sessionId);
    var outcomes = new List<ObjectDeletionOutcome>();
    var progress = state.JobProgress[jobId];
    var jobStatus = DeletionJobStatus.Completed;

    try
    {
      foreach (var objectId in confirmation.TargetObjectIds)
      {
        cancellationToken.ThrowIfCancellationRequested();

        var outcome = await DeleteWithRetryAsync(
            repository,
            confirmation.ObjectType,
            objectId,
            confirmation.MetadataKey,
            cancellationToken);

        outcomes.Add(outcome);
        progress.ProcessedCount++;
      }

      var successCount = outcomes.Count(o => o.Succeeded);
      if (successCount == 0)
        jobStatus = DeletionJobStatus.Failed;
    }
    catch (Exception)
    {
      jobStatus = DeletionJobStatus.Failed;
    }

    state.Jobs[jobId] = new DeletionJob
    {
      JobId = jobId,
      ObjectType = confirmation.ObjectType,
      MetadataKey = confirmation.MetadataKey,
      TargetObjectIds = confirmation.TargetObjectIds,
      Status = jobStatus,
      StartedAt = state.Jobs[jobId].StartedAt,
      CompletedAt = DateTime.UtcNow,
      Outcomes = outcomes
    };
    progress.Status = jobStatus;
  }

  private static async Task<ObjectDeletionOutcome> DeleteWithRetryAsync(
      IStripeMetadataRepository repository,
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
        var result = await repository.UpdateMetadataRemoveKeyAsync(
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
    var cache = new ScanResultCache(_sessionContext, _registry);
    var result = cache.Get(scanId)
        ?? (State.ScanResult?.ScanId == scanId ? State.ScanResult : null);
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
}
