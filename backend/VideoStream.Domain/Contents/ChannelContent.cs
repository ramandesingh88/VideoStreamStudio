using VideoStream.Domain.Common;

namespace VideoStream.Domain.Contents;

public sealed class ChannelContent : AuditableEntity
{
    public Guid ChannelId { get; private set; }

    public Guid ContentId { get; private set; }

    private ChannelContent(
        DateTimeOffset createdAtUtc)
        : base(createdAtUtc)
    {
        
    }

    public static ChannelContent Create(
        Guid channelId,
        Guid contentId,
        DateTimeOffset createdAtUtc)
    {
        if (channelId == Guid.Empty)
            throw new ArgumentException(
                "Channel ID cannot be empty.",
                nameof(channelId));

        if (contentId == Guid.Empty)
            throw new ArgumentException(
                "Content ID cannot be empty.",
                nameof(contentId));


        return new ChannelContent(createdAtUtc)
        {
            ChannelId = channelId,
            ContentId = contentId
        };
    }
}
