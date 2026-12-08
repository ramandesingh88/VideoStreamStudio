using VideoStream.Domain.Identity;
using VideoStream.InfraStructure.Persistence.Repositories;
using VideoStream.InfraStructure.Persistence;
using VideoStream.Application.Workspaces;
using Microsoft.EntityFrameworkCore;
using VideoStream.Domain.Workspaces;

namespace VideoStream.Tests.InfraStructure;

public sealed class PersonalWorkspaceCreationTests
{
    [Fact]
    public async Task CreatePersonalWorkspaceAsync_PersistsWorkspaceAndActiveOwnerMembership()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            $"personal-{Guid.NewGuid():N}@example.com",
            "Personal Workspace Owner",
            now);

        await scope.Context.Users.AddAsync(user);
        await scope.Context.SaveChangesAsync();

        var userRepository = new UserRepository(scope.Context);
        var workspaceRepository = new WorkspaceRepository(scope.Context);
        var membershipRepository =
            new WorkspaceMembershipRepository(scope.Context);

        var applicationTransaction =
            new ApplicationTransaction(scope.Context);

        var workspaceService = new WorkspaceService(
            userRepository,
            workspaceRepository,
            membershipRepository,
            applicationTransaction);

        var result = await workspaceService.CreatePersonalWorkspaceAsync(
            user.Id);

        Assert.NotEqual(Guid.Empty, result.WorkspaceId);
        Assert.Equal("Personal Workspace", result.Name);
        Assert.Equal(WorkspaceType.Personal, result.Type);
        Assert.Equal(user.Id, result.OwnerUserId);
        Assert.Equal(user.Id, result.CreatedByUserId);

        var persistedWorkspace = await scope.Context.Workspaces
            .AsNoTracking()
            .SingleOrDefaultAsync(
                workspace => workspace.Id == result.WorkspaceId);

        Assert.NotNull(persistedWorkspace);
        Assert.Equal(WorkspaceType.Personal, persistedWorkspace.Type);
        Assert.Equal(user.Id, persistedWorkspace.OwnerUserId);

        var persistedMembership =
            await scope.Context.WorkspaceMemberships
                .AsNoTracking()
                .SingleOrDefaultAsync(membership =>
                    membership.WorkspaceId == result.WorkspaceId &&
                    membership.UserId == user.Id);

        Assert.NotNull(persistedMembership);
        Assert.Equal(WorkspaceRole.Owner, persistedMembership.Role);
        Assert.Equal(
            WorkspaceMembershipStatus.Active,
            persistedMembership.Status);
    }
}
