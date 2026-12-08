using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VideoStream.Domain.Contents;
using VideoStream.Domain.Channels;

namespace VideoStream.Infrastructure.Persistence.Configurations;

public sealed class ChannelContentConfiguration : IEntityTypeConfiguration<ChannelContent>
{
    public void Configure(EntityTypeBuilder<ChannelContent> builder)
    {
        builder.ToTable("channel_contents");

        builder.HasKey(channelContent => new
        {
            channelContent.ChannelId,
            channelContent.ContentId
        });

        builder.Property(channelContent => channelContent.ChannelId)
            .IsRequired();

        builder.Property(channelContent => channelContent.ContentId)
            .IsRequired();

        builder.Property(channelContent => channelContent.CreatedAtUtc)
            .IsRequired();

        builder.Property(channelContent => channelContent.UpdatedAtUtc);

        // A content item can be associated with a channel only once.
        builder.HasIndex(channelContent => new
        {
            channelContent.ChannelId,
            channelContent.ContentId
        }).IsUnique();

        // Channel relationship.
        builder.HasOne<Channel>()
            .WithMany()
            .HasForeignKey(channelContent => channelContent.ChannelId)
            .OnDelete(DeleteBehavior.Restrict);

        // Content relationship.
        builder.HasOne<Content>()
            .WithMany()
            .HasForeignKey(channelContent => channelContent.ContentId)
            .OnDelete(DeleteBehavior.Restrict);
    }   
}
