using StripeMetadataManager.Application.Dtos;

namespace StripeMetadataManager.Application.Interfaces;

public interface IMetadataDeletionService
{
    DeletionPreviewDto PrepareDeletion(Guid scanId, string objectType, string key);
    DeletionPreviewDto? GetDeletionPreview(Guid confirmationToken);
    Task<Guid> ConfirmDeletionAsync(Guid confirmationToken, CancellationToken cancellationToken = default);
    DeletionProgressDto GetDeletionProgress(Guid jobId);
    DeletionResultDto? GetDeletionResult(Guid jobId);
}
