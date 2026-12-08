using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VideoStream.Domain.Channels;
using VideoStream.Domain.Identity;
using VideoStream.Domain.Workspaces;

namespace VideoStream.Infrastructure.Persistence.Configurations;

public sealed class ChannelConfiguration : IEntityTypeConfiguration<Channel>
{
    public void Configure(EntityTypeBuilder<Channel> builder)
    {
        builder.ToTable("channels");

        builder.HasKey(channel => channel.Id);

        builder.Property(channel => channel.WorkspaceId)
            .IsRequired();

        builder.Property(channel => channel.CreatedByUserId)
            .IsRequired();

        builder.Property(channel => channel.Name)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(channel => channel.Description)
            .HasMaxLength(1000);

            builder.Property(channel => channel.AvatarUrl)
            .HasMaxLength(2048);

        builder.Property(channel => channel.BannerUrl)
            .HasMaxLength(2048);

        builder.Property(channel => channel.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(channel => channel.CreatedAtUtc)
            .IsRequired();

        builder.Property(channel => channel.UpdatedAtUtc);

        // Channel handles are unique within a workspace.
        builder.HasIndex(channel => new
        {
            channel.WorkspaceId,
            channel.Handle
        }).IsUnique();

        builder.HasIndex(channel => new
        {
            channel.WorkspaceId,
            channel.Status
        });

        builder.HasIndex(channel => channel.CreatedByUserId);

        builder.HasOne<Workspace>()
            .WithMany()
            .HasForeignKey(channel => channel.WorkspaceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(channel => channel.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
