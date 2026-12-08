using VideoStream.Domain.Workspaces;
using VideoStream.InfraStructure.Persistence.Repositories;
using VideoStream.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace VideoStream.Tests.InfraStructure.Repositories;

public sealed class WorkspaceMembershipRepositoryTests
{
    [Fact]
    public async Task AddAsync_AndGetByIdAsync_PersistsMembership()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            $"test-{Guid.NewGuid():N}@example.com",
            "Test User",
            now);

        var workspace = Workspace.CreateBusiness(
            "Test Workspace",
            user.Id,
            now);

        var membership = WorkspaceMembership.CreateOwnerMembership(
            workspace.Id,
            user.Id,
            now);

        await scope.Context.Users.AddAsync(user);
        await scope.Context.Workspaces.AddAsync(workspace);

        var repository =
            new WorkspaceMembershipRepository(scope.Context);

        await repository.AddAsync(membership);
        await scope.Context.SaveChangesAsync();

        var result = await repository.GetByIdAsync(membership.Id);

        Assert.NotNull(result);
        Assert.Equal(membership.Id, result.Id);
        Assert.Equal(workspace.Id, result.WorkspaceId);
        Assert.Equal(user.Id, result.UserId);
        Assert.Equal(user.Id, result.AddedByUserId);
        Assert.Equal(WorkspaceRole.Owner, result.Role);
        Assert.Equal(WorkspaceMembershipStatus.Active, result.Status);
    }

    [Fact]
    public async Task GetByWorkspaceAndUserAsync_ReturnsMatchingMembership()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var now = DateTimeOffset.UtcNow;

        var owner = User.Create(
            $"owner-{Guid.NewGuid():N}@example.com",
            "Workspace Owner",
            now);

        var member = User.Create(
            $"member-{Guid.NewGuid():N}@example.com",
            "Workspace Member",
            now);

        var workspace = Workspace.CreateBusiness(
            "Test Workspace",
            owner.Id,
            now);

        var ownerMembership = WorkspaceMembership.CreateOwnerMembership(
            workspace.Id,
            owner.Id,
            now);

        var memberMembership = WorkspaceMembership.CreateInvitation(
            workspace.Id,
            member.Id,
            owner.Id,
            WorkspaceRole.Member,
            now);

        await scope.Context.Users.AddRangeAsync(owner, member);
        await scope.Context.Workspaces.AddAsync(workspace);

        await scope.Context.WorkspaceMemberships.AddRangeAsync(
            ownerMembership,
            memberMembership);

        await scope.Context.SaveChangesAsync();

        var repository =
            new WorkspaceMembershipRepository(scope.Context);

        var result = await repository.GetByWorkspaceAndUserAsync(
            workspace.Id,
            member.Id);

        Assert.NotNull(result);
        Assert.Equal(memberMembership.Id, result.Id);
        Assert.Equal(workspace.Id, result.WorkspaceId);
        Assert.Equal(member.Id, result.UserId);
        Assert.Equal(WorkspaceRole.Member, result.Role);
        Assert.Equal(WorkspaceMembershipStatus.Pending, result.Status);
    }

    [Fact]
    public async Task GetByWorkspaceAsync_FiltersAndOrdersMemberships()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var now = DateTimeOffset.UtcNow;

        var owner = User.Create(
            $"owner-{Guid.NewGuid():N}@example.com",
            "Workspace Owner",
            now);

        var member1 = User.Create(
            $"member1-{Guid.NewGuid():N}@example.com",
            "Member One",
            now);

        var member2 = User.Create(
            $"member2-{Guid.NewGuid():N}@example.com",
            "Member Two",
            now);

        var otherUser = User.Create(
            $"other-{Guid.NewGuid():N}@example.com",
            "Other User",
            now);

        var workspace = Workspace.CreateBusiness(
            "Test Workspace",
            owner.Id,
            now);

        var otherWorkspace = Workspace.CreateBusiness(
            "Other Workspace",
            otherUser.Id,
            now);

        var memberships = new[]
        {
            WorkspaceMembership.CreateOwnerMembership(
                workspace.Id, owner.Id, now.AddMinutes(-3)),

            WorkspaceMembership.CreateInvitation(
                workspace.Id, member1.Id, owner.Id,
                WorkspaceRole.Member, now.AddMinutes(-1)),

            WorkspaceMembership.CreateInvitation(
                workspace.Id, member2.Id, owner.Id,
                WorkspaceRole.Viewer, now.AddMinutes(-2)),

            WorkspaceMembership.CreateOwnerMembership(
                otherWorkspace.Id, otherUser.Id, now)
        };

        await scope.Context.Users.AddRangeAsync(
            owner, member1, member2, otherUser);

        await scope.Context.Workspaces.AddRangeAsync(
            workspace, otherWorkspace);

        await scope.Context.WorkspaceMemberships.AddRangeAsync(memberships);
        await scope.Context.SaveChangesAsync();

        var repository =
            new WorkspaceMembershipRepository(scope.Context);

        var result = await repository.GetByWorkspaceAsync(
            workspace.Id,
            skip: 0,
            take: 10);

        Assert.Equal(3, result.Count);

        Assert.All(
            result,
            membership => Assert.Equal(
                workspace.Id,
                membership.WorkspaceId));

        // Newest first: Member One, Member Two, Owner.
        Assert.Equal(memberships[1].Id, result[0].Id);
        Assert.Equal(memberships[2].Id, result[1].Id);
        Assert.Equal(memberships[0].Id, result[2].Id);
    }

    [Fact]
    public async Task GetByUserAsync_ReturnsMembershipsAcrossWorkspaces()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var now = DateTimeOffset.UtcNow;

        var owner1 = User.Create(
            $"owner1-{Guid.NewGuid():N}@example.com",
            "Owner One",
            now);

        var owner2 = User.Create(
            $"owner2-{Guid.NewGuid():N}@example.com",
            "Owner Two",
            now);

        var member = User.Create(
            $"member-{Guid.NewGuid():N}@example.com",
            "Workspace Member",
            now);

        var workspace1 = Workspace.CreateBusiness(
            "Workspace One",
            owner1.Id,
            now.AddMinutes(-2));

        var workspace2 = Workspace.CreateBusiness(
            "Workspace Two",
            owner2.Id,
            now);

        var memberships = new[]
        {
            WorkspaceMembership.CreateInvitation(
                workspace1.Id,
                member.Id,
                owner1.Id,
                WorkspaceRole.Member,
                now.AddMinutes(-2)),

            WorkspaceMembership.CreateInvitation(
                workspace2.Id,
                member.Id,
                owner2.Id,
                WorkspaceRole.Viewer,
                now.AddMinutes(-1)),

            WorkspaceMembership.CreateOwnerMembership(
                workspace1.Id,
                owner1.Id,
                now.AddMinutes(-2)),

            WorkspaceMembership.CreateOwnerMembership(
                workspace2.Id,
                owner2.Id,
                now)
        };

        await scope.Context.Users.AddRangeAsync(
            owner1, owner2, member);

        await scope.Context.Workspaces.AddRangeAsync(
            workspace1, workspace2);

        await scope.Context.WorkspaceMemberships.AddRangeAsync(memberships);
        await scope.Context.SaveChangesAsync();

        var repository =
            new WorkspaceMembershipRepository(scope.Context);

        var result = await repository.GetByUserAsync(
            member.Id,
            skip: 0,
            take: 10);

        Assert.Equal(2, result.Count);

        Assert.All(
            result,
            membership => Assert.Equal(member.Id, membership.UserId));

        // Newest first: Workspace Two, then Workspace One.
        Assert.Equal(memberships[1].Id, result[0].Id);
        Assert.Equal(memberships[0].Id, result[1].Id);
    }

    [Fact]
    public async Task GetByWorkspaceAsync_PaginatesMemberships()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var now = DateTimeOffset.UtcNow;

        var owner = User.Create(
            $"owner-{Guid.NewGuid():N}@example.com",
            "Owner",
            now);

        var members = Enumerable.Range(1, 3)
            .Select(index => User.Create(
                $"member{index}-{Guid.NewGuid():N}@example.com",
                $"Member {index}",
                now))
            .ToArray();

        var workspace = Workspace.CreateBusiness(
            "Test Workspace",
            owner.Id,
            now);

        var memberships = new[]
        {
            WorkspaceMembership.CreateOwnerMembership(
                workspace.Id, owner.Id, now.AddMinutes(-4)),

            WorkspaceMembership.CreateInvitation(
                workspace.Id, members[0].Id, owner.Id,
                WorkspaceRole.Member, now.AddMinutes(-3)),

            WorkspaceMembership.CreateInvitation(
                workspace.Id, members[1].Id, owner.Id,
                WorkspaceRole.Member, now.AddMinutes(-2)),

            WorkspaceMembership.CreateInvitation(
                workspace.Id, members[2].Id, owner.Id,
                WorkspaceRole.Member, now.AddMinutes(-1))
        };

        await scope.Context.Users.AddAsync(owner);
        await scope.Context.Users.AddRangeAsync(members);
        await scope.Context.Workspaces.AddAsync(workspace);
        await scope.Context.WorkspaceMemberships.AddRangeAsync(memberships);
        await scope.Context.SaveChangesAsync();

        var repository =
            new WorkspaceMembershipRepository(scope.Context);

        var result = await repository.GetByWorkspaceAsync(
            workspace.Id,
            skip: 1,
            take: 2);

        Assert.Equal(2, result.Count);

        // Newest first, skipping the newest membership.
        Assert.Equal(memberships[2].Id, result[0].Id);
        Assert.Equal(memberships[1].Id, result[1].Id);
    }

    [Fact]
    public async Task GetByUserAsync_PaginatesMemberships()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var now = DateTimeOffset.UtcNow;

        var owners = Enumerable.Range(1, 3)
            .Select(index => User.Create(
                $"owner{index}-{Guid.NewGuid():N}@example.com",
                $"Owner {index}",
                now))
            .ToArray();

        var member = User.Create(
            $"member-{Guid.NewGuid():N}@example.com",
            "Workspace Member",
            now);

        var workspaces = Enumerable.Range(1, 3)
            .Select(index => Workspace.CreateBusiness(
                $"Workspace {index}",
                owners[index - 1].Id,
                now.AddMinutes(-index)))
            .ToArray();

        var memberships = Enumerable.Range(0, 3)
            .Select(index => WorkspaceMembership.CreateInvitation(
                workspaces[index].Id,
                member.Id,
                owners[index].Id,
                WorkspaceRole.Member,
                now.AddMinutes(-3 + index)))
            .ToArray();

        await scope.Context.Users.AddRangeAsync(owners);
        await scope.Context.Users.AddAsync(member);
        await scope.Context.Workspaces.AddRangeAsync(workspaces);
        await scope.Context.WorkspaceMemberships.AddRangeAsync(memberships);
        await scope.Context.SaveChangesAsync();

        var repository =
            new WorkspaceMembershipRepository(scope.Context);

        var result = await repository.GetByUserAsync(
            member.Id,
            skip: 1,
            take: 1);

        Assert.Single(result);

        // Newest first: skip the newest and return the second newest.
        Assert.Equal(memberships[1].Id, result[0].Id);
    }

    [Fact]
    public async Task GetByIdAsync_WithEmptyMembershipId_ThrowsArgumentException()
    {   
        var fixture = new PostgreSqlDatabaseFixture();
        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new WorkspaceMembershipRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentException>(
            () => repository.GetByIdAsync(Guid.Empty));
    }

    [Fact]
    public async Task GetByWorkspaceAndUserAsync_WithEmptyWorkspaceId_ThrowsArgumentException()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new WorkspaceMembershipRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentException>(
            () => repository.GetByWorkspaceAndUserAsync(
                Guid.Empty, Guid.NewGuid()));
    }

    [Fact]
    public async Task GetByWorkspaceAndUserAsync_WithEmptyUserId_ThrowsArgumentException()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new WorkspaceMembershipRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentException>(
            () => repository.GetByWorkspaceAndUserAsync(
                Guid.NewGuid(), Guid.Empty));
    }

    [Fact]
    public async Task GetByWorkspaceAsync_WithEmptyWorkspaceId_ThrowsArgumentException()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new WorkspaceMembershipRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentException>(
            () => repository.GetByWorkspaceAsync(Guid.Empty, 0, 10));
    }

    [Fact]
    public async Task GetByUserAsync_WithEmptyUserId_ThrowsArgumentException()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new WorkspaceMembershipRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentException>(
            () => repository.GetByUserAsync(Guid.Empty, 0, 10));
    }

    [Fact]
    public async Task GetByWorkspaceAsync_WithInvalidPagination_ThrowsArgumentOutOfRangeException()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new WorkspaceMembershipRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => repository.GetByWorkspaceAsync(Guid.NewGuid(), -1, 10));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => repository.GetByWorkspaceAsync(Guid.NewGuid(), 0, 0));
    }

    [Fact]
    public async Task GetByUserAsync_WithInvalidPagination_ThrowsArgumentOutOfRangeException()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new WorkspaceMembershipRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => repository.GetByUserAsync(Guid.NewGuid(), -1, 10));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => repository.GetByUserAsync(Guid.NewGuid(), 0, 0));
    }

    [Fact]
    public async Task Update_PersistsMembershipChanges()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var now = DateTimeOffset.UtcNow;

        var owner = User.Create(
            $"owner-{Guid.NewGuid():N}@example.com",
            "Workspace Owner",
            now);

        var member = User.Create(
            $"member-{Guid.NewGuid():N}@example.com",
            "Workspace Member",
            now);

        var workspace = Workspace.CreateBusiness(
            "Test Workspace",
            owner.Id,
            now);

        var membership = WorkspaceMembership.CreateInvitation(
            workspace.Id,
            member.Id,
            owner.Id,
            WorkspaceRole.Member,
            now);

        await scope.Context.Users.AddRangeAsync(owner, member);
        await scope.Context.Workspaces.AddAsync(workspace);
        await scope.Context.WorkspaceMemberships.AddAsync(membership);
        await scope.Context.SaveChangesAsync();

        var repository =
            new WorkspaceMembershipRepository(scope.Context);

        var existingMembership = await repository.GetByIdAsync(
            membership.Id);

        Assert.NotNull(existingMembership);

        existingMembership.AcceptInvitation(now.AddMinutes(1));

        existingMembership.ChangeRole(
            WorkspaceRole.Administrator,
            now.AddMinutes(2));

        repository.Update(existingMembership);

        await scope.Context.SaveChangesAsync();

        var updatedMembership = await repository.GetByIdAsync(
            membership.Id);

        Assert.NotNull(updatedMembership);
        Assert.Equal(WorkspaceRole.Administrator, updatedMembership.Role);
        Assert.Equal(WorkspaceMembershipStatus.Active, updatedMembership.Status);
        Assert.Equal(now.AddMinutes(2), updatedMembership.UpdatedAtUtc);
    }

    [Fact]
    public async Task GetByWorkspaceAndUserAsync_AndListQueries_DoNotTrackReturnedEntities()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var now = DateTimeOffset.UtcNow;

        var owner = User.Create(
            $"owner-{Guid.NewGuid():N}@example.com",
            "Workspace Owner",
            now);

        var member = User.Create(
            $"member-{Guid.NewGuid():N}@example.com",
            "Workspace Member",
            now);

        var workspace = Workspace.CreateBusiness(
            "Test Workspace",
            owner.Id,
            now);

        var membership = WorkspaceMembership.CreateInvitation(
            workspace.Id,
            member.Id,
            owner.Id,
            WorkspaceRole.Member,
            now);

        membership.AcceptInvitation(now.AddMinutes(1));

        await scope.Context.Users.AddRangeAsync(owner, member);
        await scope.Context.Workspaces.AddAsync(workspace);
        await scope.Context.WorkspaceMemberships.AddAsync(membership);
        await scope.Context.SaveChangesAsync();

        var repository =
            new WorkspaceMembershipRepository(scope.Context);

        var workspaceMemberships = await repository.GetByWorkspaceAsync(
            workspace.Id, 0, 10);

        var userMemberships = await repository.GetByUserAsync(
            member.Id, 0, 10);

        Assert.Single(workspaceMemberships);
        Assert.Single(userMemberships);

        Assert.Equal(
            EntityState.Detached,
            scope.Context.Entry(workspaceMemberships[0]).State);

        Assert.Equal(
            EntityState.Detached,
            scope.Context.Entry(userMemberships[0]).State);
    }
}
