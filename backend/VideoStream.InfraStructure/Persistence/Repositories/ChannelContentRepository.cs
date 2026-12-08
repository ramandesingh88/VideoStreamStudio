using VideoStream.Application.Contents;
using VideoStream.Domain.Contents;
using VideoStream.InfraStructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace VideoStream.InfraStructure.Persistence.Repositories;

public sealed class ChannelContentRepository : IChannelContentRepository
{
    private readonly VideoStreamDbContext _dbContext;

    public ChannelContentRepository(VideoStreamDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<ChannelContent?> GetByIdAsync(
        Guid channelContentId,
        CancellationToken cancellationToken = default)
    {
        if (channelContentId == Guid.Empty)
            throw new ArgumentException(
                "Channel content ID cannot be empty.",
                nameof(channelContentId));

        return await _dbContext.ChannelContents
            .FirstOrDefaultAsync(
                channelContent => channelContent.Id == channelContentId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<ChannelContent>> GetByChannelAsync(
        Guid channelId,
        CancellationToken cancellationToken = default)
    {
        if (channelId == Guid.Empty)
            throw new ArgumentException(
                "Channel ID cannot be empty.",
                nameof(channelId));

        return await _dbContext.ChannelContents
            .AsNoTracking()
            .Where(channelContent => channelContent.ChannelId == channelId)
            .OrderByDescending(channelContent => channelContent.CreatedAtUtc)
            .ThenBy(channelContent => channelContent.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ChannelContent>> GetByContentAsync(
        Guid contentId,
        CancellationToken cancellationToken = default)
    {
        if (contentId == Guid.Empty)
            throw new ArgumentException(
                "Content ID cannot be empty.",
                nameof(contentId));

        return await _dbContext.ChannelContents
            .AsNoTracking()
            .Where(channelContent => channelContent.ContentId == contentId)
            .OrderByDescending(channelContent => channelContent.CreatedAtUtc)
            .ThenBy(channelContent => channelContent.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        ChannelContent channelContent,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(channelContent);

        await _dbContext.ChannelContents.AddAsync(
            channelContent,
            cancellationToken);
    }

    public void Remove(ChannelContent channelContent)
    {
        ArgumentNullException.ThrowIfNull(channelContent);

        _dbContext.ChannelContents.Remove(channelContent);
    }
}
