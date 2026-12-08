using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VideoStream.Domain.Workspaces;
using VideoStream.Domain.Identity;

namespace VideoStream.Infrastructure.Persistence.Configurations;

public sealed class WorkspaceMembershipConfiguration : IEntityTypeConfiguration<WorkspaceMembership>
{
    public void Configure(EntityTypeBuilder<WorkspaceMembership> builder)
    {
        builder.ToTable("workspace_memberships");

        builder.HasKey(membership => membership.Id);

        builder.Property(membership => membership.WorkspaceId)
            .IsRequired();

        builder.Property(membership => membership.UserId)
            .IsRequired();

        builder.Property(membership => membership.AddedByUserId)
            .IsRequired();

        builder.Property(membership => membership.Role)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(membership => membership.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(membership => membership.CreatedAtUtc)
            .IsRequired();

        builder.Property(membership => membership.UpdatedAtUtc);

        // A user can have only one membership record
        // in a particular workspace.
        builder.HasIndex(membership => new
        {
            membership.WorkspaceId,
            membership.UserId
        }).IsUnique();

        builder.HasIndex(membership => new
        {
            membership.UserId,
            membership.Status
        });

        builder.HasIndex(membership => new
        {
            membership.WorkspaceId,
            membership.Status,
            membership.Role
        });

        // Workspace relationship.
        builder.HasOne<Workspace>()
            .WithMany()
            .HasForeignKey(membership => membership.WorkspaceId)
            .OnDelete(DeleteBehavior.Restrict);

        // Member relationship.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(membership => membership.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // User who invited or added the member.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(membership => membership.AddedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

            // A workspace can have only one active Owner membership.
        builder.HasIndex(membership => membership.WorkspaceId)
            .IsUnique()
            .HasFilter("\"Role\" = 1 AND \"Status\" = 2");
    }
}
