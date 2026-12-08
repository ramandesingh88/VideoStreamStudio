using VideoStream.Application.Contents;
using Microsoft.EntityFrameworkCore;
using VideoStream.InfraStructure.Persistence;
using VideoStream.Domain.Contents;

namespace VideoStream.InfraStructure.Persistence.Repositories;

public sealed class MediaAssetRepository : IMediaAssetRepository
{
    private readonly VideoStreamDbContext _dbContext;

    public MediaAssetRepository(VideoStreamDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<MediaAsset?> GetByIdAsync(
        Guid mediaAssetId,
        CancellationToken cancellationToken = default)
    {
        if (mediaAssetId == Guid.Empty)
        {
            throw new ArgumentException(
                "Media asset ID cannot be empty.",
                nameof(mediaAssetId));
        }

        return await _dbContext.MediaAssets
            .FirstOrDefaultAsync(
                mediaAsset => mediaAsset.Id == mediaAssetId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<MediaAsset>> GetByContentAsync(
        Guid contentId,
        CancellationToken cancellationToken = default)
    {
        if (contentId == Guid.Empty)
            throw new ArgumentException(
                "Content ID cannot be empty.",
                nameof(contentId));

        return await _dbContext.MediaAssets
            .AsNoTracking()
            .Where(mediaAsset => mediaAsset.ContentId == contentId)
            .OrderByDescending(mediaAsset => mediaAsset.CreatedAtUtc)
            .ThenBy(mediaAsset => mediaAsset.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        MediaAsset mediaAsset,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mediaAsset);

        await _dbContext.MediaAssets.AddAsync(
            mediaAsset,
            cancellationToken);
    }

    public void Update(MediaAsset mediaAsset)
    {
        ArgumentNullException.ThrowIfNull(mediaAsset);

        _dbContext.MediaAssets.Update(mediaAsset);
    }
}
