using Microsoft.EntityFrameworkCore;
using VideoStream.Application.Channels;
using VideoStream.Domain.Channels;

namespace VideoStream.InfraStructure.Persistence.Repositories;

public sealed class ChannelRepository : IChannelRepository
{
    private readonly VideoStreamDbContext _dbContext;

    public ChannelRepository(VideoStreamDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Channel?> GetByIdAsync(
        Guid channelId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            channelId.ToString(),
            nameof(channelId));

        return await _dbContext.Channels
            .FirstOrDefaultAsync(
                channel => channel.Id == channelId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Channel>> GetByWorkspaceAsync(
        Guid workspaceId,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        if (workspaceId == Guid.Empty)
        throw new ArgumentException(
            "Workspace ID cannot be empty.",
            nameof(workspaceId));

        if (skip < 0)
            throw new ArgumentOutOfRangeException(nameof(skip));

        if (take <= 0)
            throw new ArgumentOutOfRangeException(nameof(take));

        return await _dbContext.Channels
            .AsNoTracking()
            .Where(channel => channel.WorkspaceId == workspaceId)
            .OrderByDescending(channel => channel.CreatedAtUtc)
            .ThenBy(channel => channel.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        Channel channel,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(channel, nameof(channel));

        await _dbContext.Channels.AddAsync(channel, cancellationToken);
    }

    public void Update(Channel channel)
    {
        ArgumentNullException.ThrowIfNull(channel, nameof(channel));

        _dbContext.Channels.Update(channel);
    }
}
