using Microsoft.Extensions.DependencyInjection;
using StripeMetadataManager.Application.Dtos;
using StripeMetadataManager.Application.Interfaces;
using StripeMetadataManager.Application.Stores;
using StripeMetadataManager.Domain.Entities;
using StripeMetadataManager.Domain.Enums;
using StripeMetadataManager.Domain.Interfaces;

namespace StripeMetadataManager.Application.Services;

public sealed class MetadataScanService : IMetadataScanService
{
  public const decimal UnderusedThresholdPercent = 10;
  public const int MaxSampleObjectIds = 100;

  private static readonly StripeObjectType[] AllObjectTypes = Enum.GetValues<StripeObjectType>();

  private readonly IServiceScopeFactory _scopeFactory;
  private readonly IStripeConnectionService _connectionService;
  private readonly IScanStateStore _scanStateStore;
  private readonly SessionContext _sessionContext;
  private readonly SessionStateRegistry _registry;

  public MetadataScanService(
      IServiceScopeFactory scopeFactory,
      IStripeConnectionService connectionService,
      IScanStateStore scanStateStore,
      SessionContext sessionContext,
      SessionStateRegistry registry)
  {
    _scopeFactory = scopeFactory;
    _connectionService = connectionService;
    _scanStateStore = scanStateStore;
    _sessionContext = sessionContext;
    _registry = registry;
  }

  public Task<Guid> StartScanAsync(CancellationToken cancellationToken = default)
  {
    if (!_connectionService.IsConnected)
      throw new InvalidOperationException("Connect to Stripe before starting a scan.");

    if (_scanStateStore.Progress.Status == ScanStatus.Running)
      throw new InvalidOperationException("A scan is already in progress.");

    var scanId = Guid.NewGuid();
    _scanStateStore.CurrentScanId = scanId;
    _scanStateStore.ScanResult = null;

    var progress = _scanStateStore.Progress;
    progress.Status = ScanStatus.Running;
    progress.CurrentObjectType = null;
    progress.ProcessedObjectCount = 0;
    progress.CompletedObjectTypes = 0;
    progress.TotalObjectTypes = AllObjectTypes.Length;
    progress.LastUpdatedAt = DateTime.UtcNow;

    var sessionId = _sessionContext.SessionId;
    _ = Task.Run(async () =>
    {
      using var ambient = AmbientSessionScope.Begin(sessionId);
      await using var scope = _scopeFactory.CreateAsyncScope();
      var repository = scope.ServiceProvider.GetRequiredService<IStripeMetadataRepository>();
      var analyzer = scope.ServiceProvider.GetRequiredService<IMetadataUsageAnalyzer>();
      var resultCache = scope.ServiceProvider.GetRequiredService<ScanResultCache>();
      await RunScanAsync(sessionId, scanId, repository, analyzer, resultCache, CancellationToken.None);
    }, CancellationToken.None);

    return Task.FromResult(scanId);
  }

  public ScanProgressDto GetScanProgress()
  {
    var progress = _scanStateStore.Progress;
    return new ScanProgressDto
    {
      ScanId = _scanStateStore.CurrentScanId,
      Status = progress.Status.ToString(),
      CurrentObjectType = progress.CurrentObjectType?.ToString(),
      ProcessedObjectCount = progress.ProcessedObjectCount,
      CompletedObjectTypes = progress.CompletedObjectTypes,
      TotalObjectTypes = progress.TotalObjectTypes
    };
  }

  public MetadataScanResultDto? GetScanResult(Guid scanId)
  {
    var result = ResolveScanResult(scanId);
    if (result is null)
      return null;

    if (result.Status is not ScanStatus.Completed and not ScanStatus.Failed)
      return null;

    return MapToDto(result);
  }

  public MetadataKeyFindingDetailDto? GetFindingDetail(Guid scanId, string objectType, string key)
  {
    var result = ResolveScanResult(scanId);
    if (result is null || result.Status is not ScanStatus.Completed and not ScanStatus.Failed)
      return null;

    if (!Enum.TryParse<StripeObjectType>(objectType, ignoreCase: true, out var parsedType))
      return null;

    var finding = result.Findings.FirstOrDefault(f =>
        f.ObjectType == parsedType && f.Key.Equals(key, StringComparison.Ordinal));

    if (finding is null)
      return null;

    return MapFindingDetail(finding);
  }

  private MetadataScanResult? ResolveScanResult(Guid scanId)
  {
    var cache = new ScanResultCache(_sessionContext, _registry);
    return cache.Get(scanId)
        ?? (_scanStateStore.ScanResult?.ScanId == scanId ? _scanStateStore.ScanResult : null);
  }

  private static MetadataKeyFindingDetailDto MapFindingDetail(MetadataKeyFinding finding) =>
      new()
      {
        ObjectType = finding.ObjectType.ToString(),
        Key = finding.Key,
        TotalObjectCount = finding.TotalObjectCount,
        ObjectsWithKeyCount = finding.ObjectsWithKeyCount,
        UsagePercent = finding.UsagePercent,
        IsUnderused = finding.IsUnderused,
        AffectedObjectIds = finding.AffectedObjectIds.ToArray()
      };

  private async Task RunScanAsync(
      Guid sessionId,
      Guid scanId,
      IStripeMetadataRepository repository,
      IMetadataUsageAnalyzer analyzer,
      ScanResultCache resultCache,
      CancellationToken cancellationToken)
  {
    var state = _registry.GetOrCreate(sessionId);
    var snapshots = new Dictionary<StripeObjectType, IReadOnlyList<StripeObjectSnapshot>>();
    var errors = new List<ScanError>();
    var objectTypeTotals = new Dictionary<StripeObjectType, int>();
    var startedAt = DateTime.UtcNow;
    var progress = state.Progress;

    try
    {
      foreach (var objectType in AllObjectTypes)
      {
        cancellationToken.ThrowIfCancellationRequested();

        progress.CurrentObjectType = objectType;
        progress.ProcessedObjectCount = 0;
        progress.LastUpdatedAt = DateTime.UtcNow;

        var objects = new List<StripeObjectSnapshot>();
        try
        {
          await foreach (var snapshot in repository.ListObjectsAsync(objectType, cancellationToken))
          {
            objects.Add(snapshot);
            progress.ProcessedObjectCount++;
            progress.LastUpdatedAt = DateTime.UtcNow;
          }
        }
        catch (Exception ex)
        {
          errors.Add(new ScanError
          {
            ObjectType = objectType,
            Message = SanitizeError(ex.Message),
            IsFatal = false
          });
        }

        snapshots[objectType] = objects;
        objectTypeTotals[objectType] = objects.Count;
        progress.CompletedObjectTypes++;
        progress.LastUpdatedAt = DateTime.UtcNow;
      }

      var findings = analyzer.Analyze(snapshots, UnderusedThresholdPercent);

      var scanResult = new MetadataScanResult
      {
        ScanId = scanId,
        StartedAt = startedAt,
        CompletedAt = DateTime.UtcNow,
        Status = ScanStatus.Completed,
        Findings = findings,
        ObjectTypeTotals = objectTypeTotals,
        Errors = errors
      };

      state.ScanResult = scanResult;
      resultCache.Save(scanResult);
      progress.Status = ScanStatus.Completed;
      progress.CurrentObjectType = null;
      progress.LastUpdatedAt = DateTime.UtcNow;
    }
    catch (Exception ex)
    {
      state.ScanResult = new MetadataScanResult
      {
        ScanId = scanId,
        StartedAt = startedAt,
        CompletedAt = DateTime.UtcNow,
        Status = ScanStatus.Failed,
        Findings = [],
        ObjectTypeTotals = objectTypeTotals,
        Errors = errors.Concat(new[]
        {
          new ScanError
          {
            ObjectType = progress.CurrentObjectType ?? StripeObjectType.Customer,
            Message = SanitizeError(ex.Message),
            IsFatal = true
          }
        }).ToList()
      };
      resultCache.Save(state.ScanResult);
      progress.Status = ScanStatus.Failed;
      progress.LastUpdatedAt = DateTime.UtcNow;
    }
  }

  private static MetadataScanResultDto MapToDto(MetadataScanResult result)
  {
    return new MetadataScanResultDto
    {
      ScanId = result.ScanId,
      StartedAt = result.StartedAt,
      CompletedAt = result.CompletedAt,
      Status = result.Status.ToString(),
      Findings = result.Findings.Select(f => new MetadataKeyFindingDto
      {
        ObjectType = f.ObjectType.ToString(),
        Key = f.Key,
        TotalObjectCount = f.TotalObjectCount,
        ObjectsWithKeyCount = f.ObjectsWithKeyCount,
        UsagePercent = f.UsagePercent,
        IsUnderused = f.IsUnderused,
        SampleObjectIds = f.AffectedObjectIds.Take(MaxSampleObjectIds).ToArray()
      }).ToArray(),
      ObjectTypeTotals = result.ObjectTypeTotals.ToDictionary(k => k.Key.ToString(), v => v.Value),
      Errors = result.Errors.Select(e => new ScanErrorDto
      {
        ObjectType = e.ObjectType.ToString(),
        Message = e.Message,
        IsFatal = e.IsFatal
      }).ToArray()
    };
  }

  private static string SanitizeError(string message)
  {
    if (message.Contains("rk_", StringComparison.Ordinal) || message.Contains("sk_", StringComparison.Ordinal))
      return "Stripe API request failed. Check your key permissions.";

    if (message.Contains("permission", StringComparison.OrdinalIgnoreCase)
        || message.Contains("not allowed", StringComparison.OrdinalIgnoreCase)
        || message.Contains("does not have access", StringComparison.OrdinalIgnoreCase))
      return "This object type requires additional read permissions on your restricted key.";

    return message;
  }
}
