using VideoStream.Domain.Identity;
using VideoStream.Domain.Workspaces;
using VideoStream.InfraStructure.Persistence.Repositories;
using VideoStream.InfraStructure.Persistence;
using VideoStream.Application.Workspaces;
using VideoStream.Application.Workspaces.Models;
using Microsoft.EntityFrameworkCore;

namespace VideoStream.Tests.InfraStructure;

public sealed class BusinessWorkspaceCreationTests
{
    [Fact]
    public async Task CreateBusinessWorkspaceAsync_PersistsWorkspaceAndActiveOwnerMembership()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            $"user-{Guid.NewGuid():N}@example.com",
            "Workspace Owner",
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

        var request = new CreateWorkspaceRequest(
            user.Id,
            "Test Business Workspace");

        var result = await workspaceService.CreateBusinessWorkspaceAsync(
            request);

        Assert.NotEqual(Guid.Empty, result.WorkspaceId);
        Assert.Equal("Test Business Workspace", result.Name);
        Assert.Equal(WorkspaceType.Business, result.Type);
        Assert.Equal(user.Id, result.OwnerUserId);
        Assert.Equal(user.Id, result.CreatedByUserId);

        var persistedWorkspace = await scope.Context.Workspaces
            .AsNoTracking()
            .SingleOrDefaultAsync(
                workspace => workspace.Id == result.WorkspaceId);

        Assert.NotNull(persistedWorkspace);
        Assert.Equal(user.Id, persistedWorkspace.OwnerUserId);
        Assert.Equal(user.Id, persistedWorkspace.CreatedByUserId);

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
