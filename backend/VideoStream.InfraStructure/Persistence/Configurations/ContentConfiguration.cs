using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VideoStream.Domain.Contents;
using VideoStream.Domain.Workspaces;
using VideoStream.Domain.Identity;

namespace VideoStream.Infrastructure.Persistence.Configurations;

public sealed class ContentConfiguration : IEntityTypeConfiguration<Content>
{
    public void Configure(EntityTypeBuilder<Content> builder)
    {
        builder.ToTable("contents");

        builder.HasKey(content => content.Id);

        builder.Property(content => content.WorkspaceId)
            .IsRequired();

        builder.Property(content => content.CreatedByUserId)
            .IsRequired();

        builder.Property(content => content.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(content => content.Description)
            .HasMaxLength(2000);

        builder.Property(content => content.Source)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(content => content.Type)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(content => content.CreatedAtUtc)
            .IsRequired();

        builder.Property(content => content.UpdatedAtUtc);

        builder.HasIndex(content => content.WorkspaceId);

        builder.HasOne<Workspace>()
            .WithMany()
            .HasForeignKey(content => content.WorkspaceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(content => content.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        }
}
