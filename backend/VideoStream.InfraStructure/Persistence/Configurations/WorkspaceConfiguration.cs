using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VideoStream.Domain.Identity;
using VideoStream.Domain.Workspaces;

namespace VideoStream.Infrastructure.Persistence.Configurations;

public sealed class WorkspaceConfiguration : IEntityTypeConfiguration<Workspace>
{
    public void Configure(EntityTypeBuilder<Workspace> builder)
    {
        builder.ToTable("workspaces");

        builder.HasKey(workspace => workspace.Id);

        builder.Property(workspace => workspace.Name)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(workspace => workspace.Type)
           .HasConversion<int>()
            .IsRequired();

        builder.Property(workspace => workspace.OwnerUserId)
            .IsRequired();

        builder.Property(workspace => workspace.CreatedByUserId)
            .IsRequired();

        builder.Property(workspace => workspace.IsActive)
            .IsRequired();

        builder.Property(workspace => workspace.CreatedAtUtc)
            .IsRequired();

        builder.Property(workspace => workspace.UpdatedAtUtc);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(workspace => workspace.OwnerUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(workspace => workspace.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(workspace => workspace.OwnerUserId);

        builder.HasIndex(workspace => new
        {
            workspace.OwnerUserId,
            workspace.Type
        });

        // A user can have only one Personal workspace.
        builder.HasIndex(workspace => workspace.OwnerUserId)
            .IsUnique()
            .HasFilter("\"Type\" = 1");
            }
}
