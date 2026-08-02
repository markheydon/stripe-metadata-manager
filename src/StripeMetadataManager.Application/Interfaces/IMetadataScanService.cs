using StripeMetadataManager.Application.Dtos;

namespace StripeMetadataManager.Application.Interfaces;

public interface IMetadataScanService
{
    Task<Guid> StartScanAsync(CancellationToken cancellationToken = default);
    ScanProgressDto GetScanProgress();
    MetadataScanResultDto? GetScanResult(Guid scanId);
    MetadataKeyFindingDetailDto? GetFindingDetail(Guid scanId, string objectType, string key);
}
