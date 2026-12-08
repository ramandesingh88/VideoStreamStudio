using VideoStream.Domain.Identity;
using VideoStream.Domain.Workspaces;
using VideoStream.InfraStructure.Persistence.Repositories;


namespace VideoStream.Tests.InfraStructure.Repositories;

public sealed class WorkspaceRepositoryTests
{
    [Fact]
    public async Task AddAsync_AndGetByIdAsync_PersistsWorkspace()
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

        await scope.Context.Users.AddAsync(user);

        var repository = new WorkspaceRepository(scope.Context);

        await repository.AddAsync(workspace);
        await scope.Context.SaveChangesAsync();

        var result = await repository.GetByIdAsync(workspace.Id);

        Assert.NotNull(result);
        Assert.Equal(workspace.Id, result.Id);
        Assert.Equal(user.Id, result.OwnerUserId);
        Assert.Equal(user.Id, result.CreatedByUserId);
        Assert.Equal("Test Workspace", result.Name);
        Assert.Equal(WorkspaceType.Business, result.Type);
        Assert.True(result.IsActive);
    }

    [Fact]
    public async Task GetPersonalWorkspaceByOwnerAsync_ReturnsPersonalWorkspace()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            $"test-{Guid.NewGuid():N}@example.com",
            "Test User",
            now);

        var personalWorkspace = Workspace.CreatePersonal(
            user.Id,
            now);

        var businessWorkspace = Workspace.CreateBusiness(
            "Business Workspace",
            user.Id,
            now);

        await scope.Context.Users.AddAsync(user);

        await scope.Context.Workspaces.AddRangeAsync(
            personalWorkspace,
            businessWorkspace);

        await scope.Context.SaveChangesAsync();

        var repository = new WorkspaceRepository(scope.Context);

        var result = await repository.GetPersonalWorkspaceByOwnerAsync(
            user.Id);

        Assert.NotNull(result);
        Assert.Equal(personalWorkspace.Id, result.Id);
        Assert.Equal(user.Id, result.OwnerUserId);
        Assert.Equal(WorkspaceType.Personal, result.Type);
    }

    [Fact]
    public async Task GetByUserAsync_ReturnsOnlyActiveMembershipsAndActiveWorkspaces()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            $"test-{Guid.NewGuid():N}@example.com",
            "Test User",
            now);

        var anotherUser = User.Create(
            $"test-{Guid.NewGuid():N}@example.com",
            "Another User",
            now);

        var workspace1 = Workspace.CreateBusiness(
            "Workspace One",
            user.Id,
            now.AddMinutes(-3));

        var workspace2 = Workspace.CreateBusiness(
            "Workspace Two",
            anotherUser.Id,
            now.AddMinutes(-1));

        var inactiveWorkspace = Workspace.CreateBusiness(
            "Inactive Workspace",
            user.Id,
            now);

        inactiveWorkspace.Deactivate(now.AddMinutes(1));

        var ownerMembership1 = WorkspaceMembership.CreateOwnerMembership(
            workspace1.Id,
            user.Id,
            now.AddMinutes(-3));

        var userMembership2 = WorkspaceMembership.CreateInvitation(
            workspace2.Id,
            user.Id,
            anotherUser.Id,
            WorkspaceRole.Member,
            now.AddMinutes(-2));

        userMembership2.AcceptInvitation(now.AddMinutes(-1));

        var ownerMembership3 = WorkspaceMembership.CreateOwnerMembership(
            inactiveWorkspace.Id,
            user.Id,
            now);

        await scope.Context.Users.AddRangeAsync(user, anotherUser);

        await scope.Context.Workspaces.AddRangeAsync(
            workspace1,
            workspace2,
            inactiveWorkspace);

        await scope.Context.WorkspaceMemberships.AddRangeAsync(
            ownerMembership1,
            userMembership2,
            ownerMembership3);

        await scope.Context.SaveChangesAsync();

        var repository = new WorkspaceRepository(scope.Context);

        var result = await repository.GetByUserAsync(
            user.Id,
            skip: 0,
            take: 10);

        Assert.Equal(2, result.Count);

        Assert.Contains(result, workspace => workspace.Id == workspace1.Id);
        Assert.Contains(result, workspace => workspace.Id == workspace2.Id);

        Assert.DoesNotContain(
            result,
            workspace => workspace.Id == inactiveWorkspace.Id);
    }

    [Fact]
    public async Task GetByUserAsync_FiltersAndPaginatesWorkspaces()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            $"test-{Guid.NewGuid():N}@example.com",
            "Test User",
            now);

        var workspaces = new[]
        {
            Workspace.CreateBusiness(
                 "Workspace One", user.Id, now.AddMinutes(-3)),

            Workspace.CreateBusiness(
                "Workspace Two", user.Id, now.AddMinutes(-1)),

            Workspace.CreateBusiness(
                "Workspace Three", user.Id, now.AddMinutes(-2))
        };

        await scope.Context.Users.AddAsync(user);
        await scope.Context.Workspaces.AddRangeAsync(workspaces);

        var memberships = workspaces
            .Select(workspace =>
                WorkspaceMembership.CreateOwnerMembership(
                    workspace.Id,
                    user.Id,
                    workspace.CreatedAtUtc))
            .ToArray();

        await scope.Context.WorkspaceMemberships.AddRangeAsync(memberships);
        await scope.Context.SaveChangesAsync();

        var repository = new WorkspaceRepository(scope.Context);

        var result = await repository.GetByUserAsync(
            user.Id,
            skip: 0,
            take: 2);

        Assert.Equal(2, result.Count);

        // Newest first: Workspace Two, then Workspace Three.
        Assert.Equal(workspaces[1].Id, result[0].Id);
        Assert.Equal(workspaces[2].Id, result[1].Id);
    }

    [Fact]
    public async Task GetByIdAsync_WithEmptyWorkspaceId_ThrowsArgumentException()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new WorkspaceRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentException>(
            () => repository.GetByIdAsync(Guid.Empty));
    }

    [Fact]
    public async Task GetPersonalWorkspaceByOwnerAsync_WithEmptyOwnerId_ThrowsArgumentException()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new WorkspaceRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentException>(
            () => repository.GetPersonalWorkspaceByOwnerAsync(Guid.Empty));
    }

    [Fact]
    public async Task GetByUserAsync_WithEmptyUserId_ThrowsArgumentException()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new WorkspaceRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentException>(
            () => repository.GetByUserAsync(Guid.Empty, 0, 10));
    }

    [Fact]
    public async Task GetByUserAsync_WithNegativeSkip_ThrowsArgumentOutOfRangeException()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new WorkspaceRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => repository.GetByUserAsync(Guid.NewGuid(), -1, 10));
    }

    [Fact]
    public async Task GetByUserAsync_WithZeroTake_ThrowsArgumentOutOfRangeException()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new WorkspaceRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => repository.GetByUserAsync(Guid.NewGuid(), 0, 0));
    }

    [Fact]
    public async Task Update_PersistsWorkspaceChanges()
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
            "Original Workspace",
            user.Id,
            now);

        await scope.Context.Users.AddAsync(user);
        await scope.Context.Workspaces.AddAsync(workspace);
        await scope.Context.SaveChangesAsync();

        var repository = new WorkspaceRepository(scope.Context);

        var existingWorkspace = await repository.GetByIdAsync(workspace.Id);

        Assert.NotNull(existingWorkspace);

        existingWorkspace.Rename(
            "Updated Workspace",
            now.AddMinutes(1));

        repository.Update(existingWorkspace);

        await scope.Context.SaveChangesAsync();

        var updatedWorkspace = await repository.GetByIdAsync(workspace.Id);

        Assert.NotNull(updatedWorkspace);
        Assert.Equal("Updated Workspace", updatedWorkspace.Name);
        Assert.Equal(now.AddMinutes(1), updatedWorkspace.UpdatedAtUtc);
    }

    [Fact]
    public async Task GetByUserAsync_DoesNotTrackReturnedEntities()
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
        await scope.Context.WorkspaceMemberships.AddAsync(membership);

        await scope.Context.SaveChangesAsync();

        var repository = new WorkspaceRepository(scope.Context);

        var result = await repository.GetByUserAsync(
            user.Id,
            skip: 0,
            take: 10);

        Assert.Single(result);

        var entityState = scope.Context.Entry(result[0]).State;

        Assert.Equal(
            Microsoft.EntityFrameworkCore.EntityState.Detached,
            entityState);
    }
}
