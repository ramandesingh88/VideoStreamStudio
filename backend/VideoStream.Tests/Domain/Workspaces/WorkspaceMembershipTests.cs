using System;
using VideoStream.Domain.Workspaces;

namespace VideoStream.Tests.Domain.Workspaces;

public class WorkspaceMembershipTests
{
    private readonly Guid _workspaceId = Guid.NewGuid();
    private readonly Guid _ownerUserId = Guid.NewGuid();
    private readonly Guid _memberUserId = Guid.NewGuid();

    private readonly DateTimeOffset _createdAt =
        new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void CreateOwnerMembership_WithValidData_CreatesActiveOwnerMembership()
    {
        var membership = WorkspaceMembership.CreateOwnerMembership(
            _workspaceId,
            _ownerUserId,
            _createdAt);

        Assert.Equal(_workspaceId, membership.WorkspaceId);
        Assert.Equal(_ownerUserId, membership.UserId);
        Assert.Equal(_ownerUserId, membership.AddedByUserId);
        Assert.Equal(WorkspaceRole.Owner, membership.Role);
        Assert.Equal(WorkspaceMembershipStatus.Active, membership.Status);
        Assert.Equal(_createdAt, membership.CreatedAtUtc);
        Assert.Null(membership.UpdatedAtUtc);
    }

    [Fact]
    public void CreateOwnerMembership_WithEmptyWorkspaceId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            WorkspaceMembership.CreateOwnerMembership(
                Guid.Empty,
                _ownerUserId,
                _createdAt));
    }

    [Fact]
    public void CreateOwnerMembership_WithEmptyOwnerUserId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            WorkspaceMembership.CreateOwnerMembership(
                _workspaceId,
                Guid.Empty,
                _createdAt));
    }

    [Fact]
    public void CreateInvitation_WithValidData_CreatesPendingMembership()
    {
        var membership = CreateInvitation();

        Assert.Equal(_workspaceId, membership.WorkspaceId);
        Assert.Equal(_memberUserId, membership.UserId);
        Assert.Equal(_ownerUserId, membership.AddedByUserId);
        Assert.Equal(WorkspaceRole.Member, membership.Role);
        Assert.Equal(WorkspaceMembershipStatus.Pending, membership.Status);
        Assert.Equal(_createdAt, membership.CreatedAtUtc);
        Assert.Null(membership.UpdatedAtUtc);
    }

    [Fact]
    public void CreateInvitation_WithEmptyWorkspaceId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            WorkspaceMembership.CreateInvitation(
                Guid.Empty,
                _memberUserId,
                _ownerUserId,
                WorkspaceRole.Member,
                _createdAt));
    }

    [Fact]
    public void CreateInvitation_WithEmptyInvitedUserId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            WorkspaceMembership.CreateInvitation(
                _workspaceId,
                Guid.Empty,
                _ownerUserId,
                WorkspaceRole.Member,
                _createdAt));
    }

    [Fact]
    public void CreateInvitation_WithEmptyInviterUserId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            WorkspaceMembership.CreateInvitation(
                _workspaceId,
                _memberUserId,
                Guid.Empty,
                WorkspaceRole.Member,
                _createdAt));
    }

    [Theory]
    [InlineData(WorkspaceRole.Owner)]
    [InlineData((WorkspaceRole)999)]
    public void CreateInvitation_WithInvalidRole_ThrowsArgumentException(
        WorkspaceRole role)
    {
        Assert.Throws<ArgumentException>(() =>
            WorkspaceMembership.CreateInvitation(
                _workspaceId,
                _memberUserId,
                _ownerUserId,
                role,
                _createdAt));
    }

    [Fact]
    public void AcceptInvitation_WhenPending_ActivatesMembership()
    {
        var membership = CreateInvitation();
        var acceptedAt = _createdAt.AddMinutes(10);

        membership.AcceptInvitation(acceptedAt);

        Assert.Equal(WorkspaceMembershipStatus.Active, membership.Status);
        Assert.Equal(acceptedAt, membership.UpdatedAtUtc);
    }

    [Fact]
    public void AcceptInvitation_WhenNotPending_ThrowsInvalidOperationException()
    {
        var membership = CreateInvitation();
        membership.AcceptInvitation(_createdAt.AddMinutes(1));

        Assert.Throws<InvalidOperationException>(() =>
            membership.AcceptInvitation(_createdAt.AddMinutes(2)));
    }

    [Fact]
    public void AcceptInvitation_WithEarlierTimestamp_ThrowsArgumentException()
    {
        var membership = CreateInvitation();

        Assert.Throws<ArgumentException>(() =>
            membership.AcceptInvitation(_createdAt.AddSeconds(-1)));
    }

    [Fact]
    public void ChangeRole_WhenActive_UpdatesRole()
    {
        var membership = CreateActiveMember();
        var updatedAt = _createdAt.AddMinutes(10);

        membership.ChangeRole(WorkspaceRole.Administrator, updatedAt);

        Assert.Equal(WorkspaceRole.Administrator, membership.Role);
        Assert.Equal(updatedAt, membership.UpdatedAtUtc);
    }

   [Fact]
    public void ChangeRole_WithSameRole_DoesNotUpdateTimestamp()
    {
        var membership = CreateActiveMember();
        var originalUpdatedAt = membership.UpdatedAtUtc;

        membership.ChangeRole(
            WorkspaceRole.Member,
            _createdAt.AddMinutes(10));

        Assert.Equal(originalUpdatedAt, membership.UpdatedAtUtc);
    }

    [Theory]
    [InlineData(WorkspaceRole.Owner)]
    [InlineData((WorkspaceRole)999)]
    public void ChangeRole_WithInvalidRole_ThrowsArgumentException(
        WorkspaceRole role)
    {
        var membership = CreateActiveMember();

        Assert.Throws<ArgumentException>(() =>
            membership.ChangeRole(role, _createdAt.AddMinutes(10)));
    }

    [Fact]
    public void ChangeRole_WhenPending_ThrowsInvalidOperationException()
    {
        var membership = CreateInvitation();

        Assert.Throws<InvalidOperationException>(() =>
            membership.ChangeRole(
                WorkspaceRole.Administrator,
                _createdAt.AddMinutes(10)));
    }

    [Fact]
    public void Suspend_WhenActiveMember_SuspendsMembership()
    {
        var membership = CreateActiveMember();
        var suspendedAt = _createdAt.AddMinutes(10);

        membership.Suspend(suspendedAt);

        Assert.Equal(WorkspaceMembershipStatus.Suspended, membership.Status);
        Assert.Equal(suspendedAt, membership.UpdatedAtUtc);
    }

    [Fact]
    public void Suspend_WhenOwner_ThrowsInvalidOperationException()
    {
        var membership = CreateOwnerMembership();

        Assert.Throws<InvalidOperationException>(() =>
            membership.Suspend(_createdAt.AddMinutes(10)));
    }

    [Fact]
    public void Suspend_WhenNotActive_ThrowsInvalidOperationException()
    {
        var membership = CreateInvitation();

        Assert.Throws<InvalidOperationException>(() =>
            membership.Suspend(_createdAt.AddMinutes(10)));
    }

    [Fact]
    public void Reactivate_WhenSuspended_ActivatesMembership()
    {
        var membership = CreateActiveMember();
        membership.Suspend(_createdAt.AddMinutes(10));

        var reactivatedAt = _createdAt.AddMinutes(20);
        membership.Reactivate(reactivatedAt);

        Assert.Equal(WorkspaceMembershipStatus.Active, membership.Status);
        Assert.Equal(reactivatedAt, membership.UpdatedAtUtc);
    }

    [Fact]
    public void Reactivate_WhenNotSuspended_ThrowsInvalidOperationException()
    {
        var membership = CreateActiveMember();

        Assert.Throws<InvalidOperationException>(() =>
            membership.Reactivate(_createdAt.AddMinutes(10)));
    }

    [Fact]
    public void Remove_WhenActiveMember_RemovesMembership()
    {
        var membership = CreateActiveMember();
        var removedAt = _createdAt.AddMinutes(10);

        membership.Remove(removedAt);

        Assert.Equal(WorkspaceMembershipStatus.Removed, membership.Status);
        Assert.Equal(removedAt, membership.UpdatedAtUtc);
    }

    [Fact]
    public void Remove_WhenAlreadyRemoved_DoesNotChangeTimestamp()
    {
        var membership = CreateActiveMember();
        membership.Remove(_createdAt.AddMinutes(10));

        var originalUpdatedAt = membership.UpdatedAtUtc;

        membership.Remove(_createdAt.AddMinutes(20));

        Assert.Equal(WorkspaceMembershipStatus.Removed, membership.Status);
        Assert.Equal(originalUpdatedAt, membership.UpdatedAtUtc);
    }

    [Fact]
    public void Remove_WhenOwner_ThrowsInvalidOperationException()
    {
        var membership = CreateOwnerMembership();

        Assert.Throws<InvalidOperationException>(() =>
            membership.Remove(_createdAt.AddMinutes(10)));
    }

    [Fact]
    public void ChangeRole_WithEarlierTimestamp_ThrowsArgumentException()
    {
        var membership = CreateActiveMember();

        Assert.Throws<ArgumentException>(() =>
            membership.ChangeRole(
                WorkspaceRole.Administrator,
                _createdAt.AddSeconds(-1)));
    }

    private WorkspaceMembership CreateInvitation()
    {
        return WorkspaceMembership.CreateInvitation(
            _workspaceId,
            _memberUserId,
            _ownerUserId,
            WorkspaceRole.Member,
            _createdAt);
    }

    private WorkspaceMembership CreateActiveMember()
    {
        var membership = CreateInvitation();
        membership.AcceptInvitation(_createdAt.AddMinutes(1));
        return membership;
    }

    private WorkspaceMembership CreateOwnerMembership()
    {
        return WorkspaceMembership.CreateOwnerMembership(
            _workspaceId,
            _ownerUserId,
            _createdAt);
    }
}
