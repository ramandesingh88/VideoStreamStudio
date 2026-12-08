using VideoStream.Domain.Contents;

namespace VideoStream.Application.Contents;

public interface IChannelContentRepository
{
    Task<ChannelContent?> GetByIdAsync(
        Guid channelContentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChannelContent>> GetByChannelAsync(
        Guid channelId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChannelContent>> GetByContentAsync(
        Guid contentId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        ChannelContent channelContent,
        CancellationToken cancellationToken = default);

    void Remove(ChannelContent channelContent);
    
}
