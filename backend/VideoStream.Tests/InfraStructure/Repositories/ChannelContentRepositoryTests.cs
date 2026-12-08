using VideoStream.Domain.Contents;
using VideoStream.Domain.Identity;
using VideoStream.Domain.Workspaces;
using VideoStream.Domain.Channels;
using VideoStream.InfraStructure.Persistence.Repositories;

namespace VideoStream.Tests.InfraStructure.Repositories;

public sealed class ChannelContentRepositoryTests
{
    [Fact]
    public async Task AddAsync_AndGetByIdAsync_PersistsChannelContent()
    {
        // Arrange
        await using var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new ChannelContentRepository(scope.Context);

        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            $"channel-content-{Guid.NewGuid():N}@example.com",
            "Channel Content Test User",
            now);

        var workspace = Workspace.CreateBusiness(
            "Channel Content Test Workspace",
            user.Id,
            now);

        scope.Context.Users.Add(user);
        scope.Context.Workspaces.Add(workspace);

        var channel = Channel.Create(
            workspace.Id,
            user.Id,
            "Test Channel",
            $"test-channel-{Guid.NewGuid():N}"[..20],
            null,
            now);

        var content = Content.Create(
            workspace.Id,
            user.Id,
            "Test Video",
            null,
            ContentSource.Uploaded,
            ContentType.Video,
            now);

        scope.Context.Channels.Add(channel);
        scope.Context.Contents.Add(content);

        var association = ChannelContent.Create(
            channel.Id,
            content.Id,
            now);

        // Act
        await repository.AddAsync(association);
        await scope.Context.SaveChangesAsync();

        var retrievedAssociation =
            await repository.GetByIdAsync(association.Id);

        // Assert
        Assert.NotNull(retrievedAssociation);
        Assert.Equal(association.Id, retrievedAssociation.Id);
        Assert.Equal(channel.Id, retrievedAssociation.ChannelId);
        Assert.Equal(content.Id, retrievedAssociation.ContentId);
    }


    [Fact]
    public async Task GetByChannelAsync_FiltersAndOrdersAssociations()
    {
        // Arrange
        await using var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new ChannelContentRepository(scope.Context);

        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            $"channel-list-{Guid.NewGuid():N}@example.com",
            "Channel List Test User",
            now);

        var workspace = Workspace.CreateBusiness(
            "Channel List Test Workspace",
            user.Id,
            now);

        scope.Context.Users.Add(user);
        scope.Context.Workspaces.Add(workspace);

        var firstChannel = Channel.Create(
            workspace.Id,
            user.Id,
            "First Channel",
            $"first-{Guid.NewGuid():N}"[..20],
            null,
            now);

        var secondChannel = Channel.Create(
            workspace.Id,
            user.Id,
            "Second Channel",
            $"second-{Guid.NewGuid():N}"[..20],
            null,
            now);

        scope.Context.Channels.AddRange(firstChannel, secondChannel);

        var contents = new[]
        {
            Content.Create(
                workspace.Id, user.Id, "Video 1", null,
                ContentSource.Uploaded, ContentType.Video, now),

            Content.Create(
                workspace.Id, user.Id, "Video 2", null,
                ContentSource.Uploaded, ContentType.Video, now),

            Content.Create(
                workspace.Id, user.Id, "Video 3", null,
                ContentSource.Uploaded, ContentType.Video, now)
        };

        scope.Context.Contents.AddRange(contents);

        var associations = new[]
        {
            ChannelContent.Create(
                firstChannel.Id,
                contents[0].Id,
                now.AddMinutes(-3)),

            ChannelContent.Create(
                firstChannel.Id,
                contents[1].Id,
                now.AddMinutes(-1)),

            ChannelContent.Create(
                firstChannel.Id,
                contents[2].Id,
                now.AddMinutes(-2)),

            ChannelContent.Create(
                secondChannel.Id,
                contents[0].Id,
                now)
        };

        foreach (var association in associations)
        {
            await repository.AddAsync(association);
        }

        await scope.Context.SaveChangesAsync();

        // Act
        var result = await repository.GetByChannelAsync(firstChannel.Id);

        // Assert
        Assert.Equal(3, result.Count);

        Assert.All(
            result,
            association => Assert.Equal(
                firstChannel.Id,
                association.ChannelId));

        // Newest first: -1 minute, -2 minutes, -3 minutes.
        Assert.Equal(
            new[]
            {
                associations[1].Id,
                associations[2].Id,
                associations[0].Id
            },
            result.Select(association => association.Id).ToArray());
    }

    [Fact]
    public async Task GetByContentAsync_FiltersAndOrdersAssociations()
    {
        // Arrange
        await using var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new ChannelContentRepository(scope.Context);

        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            $"content-channel-{Guid.NewGuid():N}@example.com",
            "Content Channel Test User",
            now);

        var workspace = Workspace.CreateBusiness(
            "Content Channel Test Workspace",
            user.Id,
            now);

        scope.Context.Users.Add(user);
        scope.Context.Workspaces.Add(workspace);

        var channels = new[]
        {
            Channel.Create(
                workspace.Id, user.Id, "Channel 1",
                $"channel1-{Guid.NewGuid():N}"[..20], null, now),

            Channel.Create(
                workspace.Id, user.Id, "Channel 2",
                $"channel2-{Guid.NewGuid():N}"[..20], null, now),

            Channel.Create(
                workspace.Id, user.Id, "Channel 3",
                $"channel3-{Guid.NewGuid():N}"[..20], null, now)
        };

        scope.Context.Channels.AddRange(channels);

        var firstContent = Content.Create(
            workspace.Id,
            user.Id,
            "First Content",
            null,
            ContentSource.Uploaded,
            ContentType.Video,
            now);

        var secondContent = Content.Create(
            workspace.Id,
            user.Id,
            "Second Content",
            null,
            ContentSource.Uploaded,
            ContentType.Video,
            now);

        scope.Context.Contents.AddRange(firstContent, secondContent);

        var associations = new[]
        {
            ChannelContent.Create(
                channels[0].Id,
                firstContent.Id,
                now.AddMinutes(-3)),

            ChannelContent.Create(
                channels[1].Id,
                firstContent.Id,
                now.AddMinutes(-1)),

            ChannelContent.Create(
                channels[2].Id,
                firstContent.Id,
                now.AddMinutes(-2)),

            ChannelContent.Create(
                channels[0].Id,
                secondContent.Id,
                now)
        };

        foreach (var association in associations)
        {
            await repository.AddAsync(association);
        }

        await scope.Context.SaveChangesAsync();

        // Act
        var result = await repository.GetByContentAsync(firstContent.Id);

        // Assert
        Assert.Equal(3, result.Count);

        Assert.All(
            result,
            association => Assert.Equal(
                firstContent.Id,
                association.ContentId));

        // Newest first: -1 minute, -2 minutes, -3 minutes.
        Assert.Equal(
            new[]
            {
                associations[1].Id,
                associations[2].Id,
                associations[0].Id
            },
            result.Select(association => association.Id).ToArray());
    }

    [Fact]
    public async Task GetByChannelAsync_WithEmptyChannelId_ThrowsArgumentException()
    {
        await using var fixture = new PostgreSqlDatabaseFixture();
        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new ChannelContentRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentException>(
            () => repository.GetByChannelAsync(Guid.Empty));
    }

    [Fact]
    public async Task GetByContentAsync_WithEmptyContentId_ThrowsArgumentException()
    {
        await using var fixture = new PostgreSqlDatabaseFixture();
        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new ChannelContentRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentException>(
            () => repository.GetByContentAsync(Guid.Empty));
    }

    [Fact]
    public async Task Remove_DeletesChannelContentAssociation()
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

        var content = Content.Create(
            workspace.Id,
            user.Id,
            "Test Content",
            null,
            ContentSource.Uploaded,
            ContentType.Video,
            now);

        await scope.Context.Users.AddAsync(user);
        await scope.Context.Workspaces.AddAsync(workspace);
        await scope.Context.Channels.AddAsync(channel);
        await scope.Context.Contents.AddAsync(content);

        var association = ChannelContent.Create(
            channel.Id,
            content.Id,
            now);

        var repository = new ChannelContentRepository(scope.Context);

        await repository.AddAsync(association);
        await scope.Context.SaveChangesAsync();

        var existingAssociation = await repository.GetByIdAsync(
            association.Id);

        Assert.NotNull(existingAssociation);

        repository.Remove(existingAssociation);
        await scope.Context.SaveChangesAsync();

        var deletedAssociation = await repository.GetByIdAsync(
            association.Id);

        Assert.Null(deletedAssociation);
    }
}
