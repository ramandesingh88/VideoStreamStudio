using VideoStream.Domain.Common;

namespace VideoStream.Domain.Workspaces;

public sealed class WorkspaceMembership : AuditableEntity
{
    public Guid WorkspaceId { get; private set; }

    public Guid UserId { get; private set; }

    public Guid AddedByUserId { get; private set; }

    public WorkspaceRole Role { get; private set; }

    public WorkspaceMembershipStatus Status { get; private set; }

    private WorkspaceMembership(
        Guid workspaceId,
        Guid userId,
        Guid addedByUserId,
        WorkspaceRole role,
        WorkspaceMembershipStatus status,
        DateTimeOffset createdAtUtc)
        : base(createdAtUtc)
    {
        WorkspaceId = workspaceId;
        UserId = userId;
        AddedByUserId = addedByUserId;
        Role = role;
        Status = status;
    }

    public static WorkspaceMembership CreateOwnerMembership(
        Guid workspaceId,
        Guid ownerUserId,
        DateTimeOffset createdAtUtc)
    {
        ValidateIdentifiers(workspaceId, ownerUserId, ownerUserId);

        return new WorkspaceMembership(
            workspaceId,
            ownerUserId,
            ownerUserId,
            WorkspaceRole.Owner,
            WorkspaceMembershipStatus.Active,
            createdAtUtc);
    }

    public static WorkspaceMembership CreateInvitation(
        Guid workspaceId,
        Guid invitedUserId,
        Guid invitedByUserId,
        WorkspaceRole role,
        DateTimeOffset invitedAtUtc)
    {
        ValidateIdentifiers(workspaceId, invitedUserId, invitedByUserId);

        if (role == WorkspaceRole.Owner ||
            !Enum.IsDefined(typeof(WorkspaceRole), role))
        {
            throw new ArgumentException(
                "A valid non-owner role is required for an invitation.",
                nameof(role));
        }

        return new WorkspaceMembership(
            workspaceId,
            invitedUserId,
            invitedByUserId,
            role,
            WorkspaceMembershipStatus.Pending,
            invitedAtUtc);
    }

    public void AcceptInvitation(DateTimeOffset acceptedAtUtc)
    {
        if (Status != WorkspaceMembershipStatus.Pending)
        {
            throw new InvalidOperationException(
                "Only pending invitations can be accepted.");
        }

        MarkAsUpdated(acceptedAtUtc);
        Status = WorkspaceMembershipStatus.Active;
    }

    public void ChangeRole(
        WorkspaceRole newRole,
        DateTimeOffset updatedAtUtc)
    {
        EnsureActive();

        if (!Enum.IsDefined(typeof(WorkspaceRole), newRole) ||
            newRole == WorkspaceRole.Owner)
        {
            throw new ArgumentException(
                "A valid non-owner role is required.",
                nameof(newRole));
        }

        if (Role == newRole)
            return;

        MarkAsUpdated(updatedAtUtc);
        Role = newRole;
    }

    public void Suspend(DateTimeOffset suspendedAtUtc)
    {
        EnsureActive();

        if (Role == WorkspaceRole.Owner)
        {
            throw new InvalidOperationException(
                "The owner membership cannot be suspended.");
        }

        MarkAsUpdated(suspendedAtUtc);
        Status = WorkspaceMembershipStatus.Suspended;
    }

    public void Remove(DateTimeOffset removedAtUtc)
    {
        if (Status == WorkspaceMembershipStatus.Removed)
            return;

        if (Role == WorkspaceRole.Owner)
        {
            throw new InvalidOperationException(
                "The owner membership cannot be removed.");
        }

        MarkAsUpdated(removedAtUtc);
        Status = WorkspaceMembershipStatus.Removed;
    }

     public void Reactivate(DateTimeOffset reactivatedAtUtc)
    {
        if (Status != WorkspaceMembershipStatus.Suspended)
        {
            throw new InvalidOperationException(
                "Only suspended memberships can be reactivated.");
        }

        MarkAsUpdated(reactivatedAtUtc);
        Status = WorkspaceMembershipStatus.Active;
    }

    private void EnsureActive()
    {
        if (Status != WorkspaceMembershipStatus.Active)
        {
            throw new InvalidOperationException(
                "Operation is allowed only for active memberships.");
        }
    }

    private static void ValidateIdentifiers(
        Guid workspaceId,
        Guid userId,
        Guid addedByUserId)
    {
        if (workspaceId == Guid.Empty)
            throw new ArgumentException("Workspace ID cannot be empty.", nameof(workspaceId));

        if (userId == Guid.Empty)
            throw new ArgumentException("User ID cannot be empty.", nameof(userId));

        if (addedByUserId == Guid.Empty)
            throw new ArgumentException("Added-by user ID cannot be empty.", nameof(addedByUserId));
    }
}
