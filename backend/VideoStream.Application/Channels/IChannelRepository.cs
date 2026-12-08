using VideoStream.Domain.Channels;

namespace VideoStream.Application.Channels;

public interface IChannelRepository
{
    Task<Channel?> GetByIdAsync(
        Guid channelId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Channel>> GetByWorkspaceAsync(
        Guid workspaceId,
        int skip,
        int take,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Channel channel,
        CancellationToken cancellationToken = default);

    void Update(Channel channel);
}
