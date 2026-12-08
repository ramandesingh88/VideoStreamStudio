using VideoStream.Domain.Contents;

namespace VideoStream.Application.Contents;

public interface IMediaAssetRepository
{
    Task<MediaAsset?> GetByIdAsync(
        Guid mediaAssetId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MediaAsset>> GetByContentAsync(
        Guid contentId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        MediaAsset mediaAsset,
        CancellationToken cancellationToken = default);

    void Update(MediaAsset mediaAsset);
}
