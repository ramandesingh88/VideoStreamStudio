using VideoStream.Domain.Channels;
using VideoStream.Domain.Workspaces;
using VideoStream.Domain.Identity;
using VideoStream.InfraStructure.Persistence.Repositories;

namespace VideoStream.Tests.InfraStructure.Repositories;

public sealed class ChannelRepositoryTests
{
    [Fact]
    public async Task AddAsync_AndGetByIdAsync_PersistsChannel()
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

        var channel = Channel.Create(
            workspace.Id,
            user.Id,
            "Test Channel",
            $"test-channel-{Guid.NewGuid():N}"[..20],
            null,
            now);

        await scope.Context.Users.AddAsync(user);
        await scope.Context.Workspaces.AddAsync(workspace);

        var repository = new ChannelRepository(scope.Context);

        await repository.AddAsync(channel);
        await scope.Context.SaveChangesAsync();

        var result = await repository.GetByIdAsync(channel.Id);

        Assert.NotNull(result);
        Assert.Equal(channel.Id, result.Id);
        Assert.Equal(workspace.Id, result.WorkspaceId);
        Assert.Equal(user.Id, result.CreatedByUserId);
        Assert.Equal("Test Channel", result.Name);
        Assert.Equal(channel.Handle, result.Handle);
    }

    [Fact]
    public async Task GetByWorkspaceAsync_FiltersAndPaginatesChannels()
    {
        var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            $"test-{Guid.NewGuid():N}@example.com",
            "Test User",
            now);

        var workspace1 = Workspace.CreateBusiness(
            "Workspace One",
            user.Id,
            now);

        var workspace2 = Workspace.CreateBusiness(
            "Workspace Two",
            user.Id,
            now);

        var channels = new[]
        {
            Channel.Create(workspace1.Id, user.Id, "Channel 1",
                $"channel-{Guid.NewGuid():N}"[..15], null, now.AddMinutes(-3)),

            Channel.Create(workspace1.Id, user.Id, "Channel 2",
                $"channel-{Guid.NewGuid():N}"[..15], null, now.AddMinutes(-1)),

            Channel.Create(workspace1.Id, user.Id, "Channel 3",
                $"channel-{Guid.NewGuid():N}"[..15], null, now.AddMinutes(-2)),

            Channel.Create(workspace2.Id, user.Id, "Channel 4",
                $"channel-{Guid.NewGuid():N}"[..15], null, now)
        };

        await scope.Context.Users.AddAsync(user);
        await scope.Context.Workspaces.AddRangeAsync(
            workspace1, workspace2);

        await scope.Context.Channels.AddRangeAsync(channels);
        await scope.Context.SaveChangesAsync();

        var repository = new ChannelRepository(scope.Context);

        var result = await repository.GetByWorkspaceAsync(
            workspace1.Id,
            skip: 0,
            take: 2);

        Assert.Equal(2, result.Count);

        Assert.All(
            result,
            channel => Assert.Equal(workspace1.Id, channel.WorkspaceId));

        // Newest first: Channel 2, then Channel 3.
        Assert.Equal(channels[1].Id, result[0].Id);
        Assert.Equal(channels[2].Id, result[1].Id);
    }

    [Fact]
    public async Task GetByWorkspaceAsync_WithEmptyWorkspaceId_ThrowsArgumentException()
    {
        var fixture = new PostgreSqlDatabaseFixture();

        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new ChannelRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentException>(
            () => repository.GetByWorkspaceAsync(
                Guid.Empty,
                skip: 0,
                take: 10));
    }

    [Fact]
    public async Task GetByWorkspaceAsync_WithNegativeSkip_ThrowsArgumentOutOfRangeException()
    {
        var fixture = new PostgreSqlDatabaseFixture();

        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new ChannelRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => repository.GetByWorkspaceAsync(
                Guid.NewGuid(),
                skip: -1,
                take: 10));
    }

    [Fact]
    public async Task GetByWorkspaceAsync_WithZeroTake_ThrowsArgumentOutOfRangeException()
    {
        var fixture = new PostgreSqlDatabaseFixture();

        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new ChannelRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => repository.GetByWorkspaceAsync(
                Guid.NewGuid(),
                skip: 0,
                take: 0));
    }

    [Fact]
    public async Task Update_PersistsChannelChanges()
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

        var channel = Channel.Create(
            workspace.Id,
            user.Id,
            "Original Channel",
            $"channel-{Guid.NewGuid():N}"[..15],
            null,
            now);

        await scope.Context.Users.AddAsync(user);
        await scope.Context.Workspaces.AddAsync(workspace);
        await scope.Context.Channels.AddAsync(channel);
        await scope.Context.SaveChangesAsync();

        var repository = new ChannelRepository(scope.Context);

        var existingChannel = await repository.GetByIdAsync(channel.Id);

        Assert.NotNull(existingChannel);

        existingChannel.UpdateDetails(
            "Updated Channel",
            existingChannel.Handle,
            "Updated description",
            now.AddMinutes(1));

        repository.Update(existingChannel);

        await scope.Context.SaveChangesAsync();

        var updatedChannel = await repository.GetByIdAsync(channel.Id);

        Assert.NotNull(updatedChannel);
        Assert.Equal("Updated Channel", updatedChannel.Name);
        Assert.Equal("Updated description", updatedChannel.Description);
        Assert.Equal(now.AddMinutes(1), updatedChannel.UpdatedAtUtc);
    }

    [Fact]
    public async Task GetByWorkspaceAsync_DoesNotTrackReturnedEntities()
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

        var channel = Channel.Create(
            workspace.Id,
            user.Id,
            "Test Channel",
            $"channel-{Guid.NewGuid():N}"[..15],
            null,
            now);

        await scope.Context.Users.AddAsync(user);
        await scope.Context.Workspaces.AddAsync(workspace);
        await scope.Context.Channels.AddAsync(channel);
        await scope.Context.SaveChangesAsync();

        var repository = new ChannelRepository(scope.Context);

        var result = await repository.GetByWorkspaceAsync(
            workspace.Id,
            skip: 0,
            take: 10);

        Assert.Single(result);

        var entityState = scope.Context.Entry(result[0]).State;

        Assert.Equal(
            Microsoft.EntityFrameworkCore.EntityState.Detached,
            entityState);
    }
}
