using VideoStream.Domain.Contents;
using VideoStream.Domain.Identity;
using VideoStream.InfraStructure.Persistence.Repositories;
using VideoStream.Domain.Workspaces;

namespace VideoStream.Tests.InfraStructure.Repositories;

public sealed class ContentRepositoryTests
{
    [Fact]
    public async Task AddAsync_AndGetByIdAsync_PersistsContent()
    {
        // Arrange
        await using var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new ContentRepository(scope.Context);  

        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            "test@example.com",
            "Test User",
            now);

        scope.Context.Users.Add(user);
        await scope.Context.SaveChangesAsync();

        var workspace = Workspace.CreateBusiness(
        "Workspace One",
        user.Id,
        now);

        scope.Context.Workspaces.Add(workspace);
        await scope.Context.SaveChangesAsync();


        var content = Content.Create(
            workspace.Id,
            user.Id,
            "Integration Test Video",
            "Test content description",
            ContentSource.Uploaded,
            ContentType.Video,
            DateTimeOffset.UtcNow);

        // Act
        await repository.AddAsync(content);
        await scope.Context.SaveChangesAsync();

        var retrievedContent =
            await repository.GetByIdAsync(content.Id);

        // Assert
        Assert.NotNull(retrievedContent);
        Assert.Equal(content.Id, retrievedContent.Id);
        Assert.Equal(workspace.Id, retrievedContent.WorkspaceId);
        Assert.Equal(user.Id, retrievedContent.CreatedByUserId);
        Assert.Equal("Integration Test Video", retrievedContent.Title);
        Assert.Equal(ContentSource.Uploaded, retrievedContent.Source);
        Assert.Equal(ContentType.Video, retrievedContent.Type);
    }


    [Fact]
    public async Task GetByWorkspaceAsync_FiltersAndPaginatesContent()
    {
        // Arrange
        await using var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new ContentRepository(scope.Context);

        var user = User.Create(
            "pagination-test@example.com",
            "Pagination Test User",
            DateTimeOffset.UtcNow);

        var workspace = Workspace.CreateBusiness(
            "Pagination Test Workspace",
            user.Id,
            DateTimeOffset.UtcNow);

        scope.Context.Users.Add(user);
        scope.Context.Workspaces.Add(workspace);

        var otherWorkspace = Workspace.CreateBusiness(
            "Other Test Workspace",
            user.Id,
            DateTimeOffset.UtcNow);

        scope.Context.Workspaces.Add(otherWorkspace);

        var baseTime = DateTimeOffset.UtcNow;

        var contentItems = new[]
        {
            Content.Create(
                workspace.Id, user.Id, "Video 1", null,
                ContentSource.Uploaded, ContentType.Video,
                baseTime.AddMinutes(-3)),

            Content.Create(
                workspace.Id, user.Id, "Video 2", null,
                ContentSource.Uploaded, ContentType.Video,
                baseTime.AddMinutes(-2)),

            Content.Create(
                workspace.Id, user.Id, "Video 3", null,
                ContentSource.Uploaded, ContentType.Video,
                baseTime.AddMinutes(-1)),

            Content.Create(
                otherWorkspace.Id, user.Id, "Other Workspace Video", null,
                ContentSource.Uploaded, ContentType.Video,
                baseTime)
        };

        foreach (var content_item in contentItems)
        {
            await repository.AddAsync(content_item);
        }

        await scope.Context.SaveChangesAsync();

        // Act
        var result = await repository.GetByWorkspaceAsync(
            workspace.Id,
            skip: 1,
            take: 1);

        // Assert
        var content = Assert.Single(result);

        Assert.Equal("Video 2", content.Title);
        Assert.Equal(workspace.Id, content.WorkspaceId);
    }

    [Fact]
    public async Task GetByWorkspaceAsync_WithEmptyWorkspaceId_ThrowsArgumentException()
    {
        await using var fixture = new PostgreSqlDatabaseFixture();
        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new ContentRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentException>(
            () => repository.GetByWorkspaceAsync(
                Guid.Empty,
                skip: 0,
                take: 10));
    }

    [Fact]
    public async Task GetByWorkspaceAsync_WithNegativeSkip_ThrowsArgumentOutOfRangeException()
    {
        await using var fixture = new PostgreSqlDatabaseFixture();
        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new ContentRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => repository.GetByWorkspaceAsync(
                Guid.NewGuid(),
                skip: -1,
                take: 10));
    }

    [Fact]
    public async Task GetByWorkspaceAsync_WithZeroTake_ThrowsArgumentOutOfRangeException()
    {
        await using var fixture = new PostgreSqlDatabaseFixture();
        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new ContentRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => repository.GetByWorkspaceAsync(
                Guid.NewGuid(),
                skip: 0,
                take: 0));
    }

    [Fact]
    public async Task Update_PersistsContentChanges()
    {
        // Arrange
        await using var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new ContentRepository(scope.Context);

        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            "update-test@example.com",
            "Update Test User",
            now);

        var workspace = Workspace.CreateBusiness(
            "Update Test Workspace",
            user.Id,
            now);

        scope.Context.Users.Add(user);
        scope.Context.Workspaces.Add(workspace);

        var content = Content.Create(
            workspace.Id,
            user.Id,
            "Original Title",
            "Original Description",
            ContentSource.Uploaded,
            ContentType.Video,
            now);

        await repository.AddAsync(content);
        await scope.Context.SaveChangesAsync();

        // Act
        var existingContent =
            await repository.GetByIdAsync(content.Id);

        Assert.NotNull(existingContent);

        existingContent.UpdateDetails(
            "Updated Title",
            "Updated Description",
            now.AddMinutes(5));

        repository.Update(existingContent);

        await scope.Context.SaveChangesAsync();

        // Assert
        var updatedContent =
            await repository.GetByIdAsync(content.Id);

        Assert.NotNull(updatedContent);
        Assert.Equal("Updated Title", updatedContent.Title);
        Assert.Equal("Updated Description", updatedContent.Description);
        Assert.Equal(
            now.AddMinutes(5),
            updatedContent.UpdatedAtUtc);
    }

    [Fact]
    public async Task GetByWorkspaceAsync_DoesNotTrackReturnedEntities()
    {
        // Arrange
        await using var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new ContentRepository(scope.Context);

        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            "tracking-test@example.com",
            "Tracking Test User",
            now);

        var workspace = Workspace.CreateBusiness(
            "Tracking Test Workspace",
            user.Id,
            now);

        scope.Context.Users.Add(user);
        scope.Context.Workspaces.Add(workspace);

        var content = Content.Create(
            workspace.Id,
            user.Id,
            "Tracking Test Video",
            null,
            ContentSource.Uploaded,
            ContentType.Video,
            now);

        await repository.AddAsync(content);
        await scope.Context.SaveChangesAsync();

        // Act
        var results = await repository.GetByWorkspaceAsync(
            workspace.Id,
            skip: 0,
            take: 10);

        // Assert
        var retrievedContent = Assert.Single(results);

        Assert.Equal(content.Id, retrievedContent.Id);

        Assert.False(
            scope.Context.Entry(retrievedContent).IsKeySet == false &&
            scope.Context.Entry(retrievedContent).State !=
                Microsoft.EntityFrameworkCore.EntityState.Detached);

        Assert.Equal(
            Microsoft.EntityFrameworkCore.EntityState.Detached,
            scope.Context.Entry(retrievedContent).State);
    }
}
