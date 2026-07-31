using StripeMetadataManager.Application.Dtos;
using StripeMetadataManager.Domain.Entities;
using StripeMetadataManager.Domain.Enums;

namespace StripeMetadataManager.Application.Interfaces;

public interface IStripeMetadataRepository
{
    IAsyncEnumerable<StripeObjectSnapshot> ListObjectsAsync(
        StripeObjectType objectType,
        CancellationToken cancellationToken = default);

    Task<StripeUpdateResult> UpdateMetadataRemoveKeyAsync(
        StripeObjectType objectType,
        string objectId,
        string metadataKey,
        CancellationToken cancellationToken = default);

    Task<StripeAccountContext> ValidateCredentialsAsync(CancellationToken cancellationToken = default);
}
