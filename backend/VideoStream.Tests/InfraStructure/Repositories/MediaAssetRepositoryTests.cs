using VideoStream.Domain.Contents;
using VideoStream.InfraStructure.Persistence.Repositories;
using VideoStream.Domain.Identity;
using VideoStream.Domain.Workspaces;

namespace VideoStream.Tests.InfraStructure.Repositories;

public sealed class MediaAssetRepositoryTests
{
    [Fact]
    public async Task AddAsync_AndGetByIdAsync_PersistsMediaAsset()
    {
        // Arrange
        await using var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new MediaAssetRepository(scope.Context);

        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            $"media-asset-{Guid.NewGuid():N}@example.com",
            "Media Asset Test User",
            now);

        var workspace = Workspace.CreateBusiness(
            "Media Asset Test Workspace",
            user.Id,
            now);

        scope.Context.Users.Add(user);
        scope.Context.Workspaces.Add(workspace);

        var content = Content.Create(
            workspace.Id,
            user.Id,
            "Media Asset Test Video",
            null,
            ContentSource.Uploaded,
            ContentType.Video,
            now);

        scope.Context.Contents.Add(content);

        var mediaAsset = MediaAsset.Create(
            content.Id,
            MediaAssetType.Original,
            ContentType.Video,
            true,
            StorageProvider.Local,
            $"test/{Guid.NewGuid():N}/original.mp4",
            "original.mp4",
            "video/mp4",
            1024,
            now);

        // Act
        await repository.AddAsync(mediaAsset);
        await scope.Context.SaveChangesAsync();

        var retrievedAsset =
            await repository.GetByIdAsync(mediaAsset.Id);

        // Assert
        Assert.NotNull(retrievedAsset);
        Assert.Equal(mediaAsset.Id, retrievedAsset.Id);
        Assert.Equal(content.Id, retrievedAsset.ContentId);
        Assert.Equal(MediaAssetType.Original, retrievedAsset.AssetType);
        Assert.Equal(ContentType.Video, retrievedAsset.MediaType);
        Assert.Equal(StorageProvider.Local, retrievedAsset.StorageProvider);
        Assert.Equal("video/mp4", retrievedAsset.MimeType);
        Assert.Equal(1024, retrievedAsset.FileSizeBytes);
        Assert.True(retrievedAsset.IsRequiredForContentReadiness);
    }


    [Fact]
    public async Task GetByContentAsync_FiltersAndOrdersMediaAssets()
    {
        // Arrange
        await using var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new MediaAssetRepository(scope.Context);

        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            $"asset-list-{Guid.NewGuid():N}@example.com",
            "Asset List Test User",
            now);

        var workspace = Workspace.CreateBusiness(
            "Asset List Test Workspace",
            user.Id,
            now);

        scope.Context.Users.Add(user);
        scope.Context.Workspaces.Add(workspace);

        var firstContent = Content.Create(
            workspace.Id,
            user.Id,
            "First Video",
            null,
            ContentSource.Uploaded,
            ContentType.Video,
            now);

        var secondContent = Content.Create(
            workspace.Id,
            user.Id,
            "Second Video",
            null,
            ContentSource.Uploaded,
            ContentType.Video,
            now);

        scope.Context.Contents.AddRange(firstContent, secondContent);

        var assets = new[]
        {
            MediaAsset.Create(
                firstContent.Id,
                MediaAssetType.Original,
                ContentType.Video,
                true,
                StorageProvider.Local,
                $"test/{Guid.NewGuid():N}/original.mp4",
                "original.mp4",
                "video/mp4",
                1024,
                now.AddMinutes(-3)),

            MediaAsset.Create(
                firstContent.Id,
                MediaAssetType.Preview,
                ContentType.Video,
                false,
                StorageProvider.Local,
                $"test/{Guid.NewGuid():N}/preview.mp4",
                "preview.mp4",
                "video/mp4",
                512,
                now.AddMinutes(-1)),

            MediaAsset.Create(
                firstContent.Id,
                MediaAssetType.VideoRendition,
                ContentType.Video,
                false,
                StorageProvider.Local,
                $"test/{Guid.NewGuid():N}/rendition.mp4",
                "rendition.mp4",
                "video/mp4",
                768,
                now.AddMinutes(-2)),

            MediaAsset.Create(
                secondContent.Id,
                MediaAssetType.Original,
                ContentType.Video,
                true,
                StorageProvider.Local,
                $"test/{Guid.NewGuid():N}/other.mp4",
                "other.mp4",
                "video/mp4",
                2048,
                now)
        };

        foreach (var asset in assets)
        {
            await repository.AddAsync(asset);
        }

        await scope.Context.SaveChangesAsync();

        // Act
        var result = await repository.GetByContentAsync(firstContent.Id);

        // Assert
        Assert.Equal(3, result.Count);

        Assert.All(
            result,
            asset => Assert.Equal(firstContent.Id, asset.ContentId));

        Assert.Equal(
            new[]
            {
                assets[1].Id,
                assets[2].Id,
                assets[0].Id
            },
            result.Select(asset => asset.Id).ToArray());
    }

    [Fact]
    public async Task GetByContentAsync_WithEmptyContentId_ThrowsArgumentException()
    {
        await using var fixture = new PostgreSqlDatabaseFixture();
        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new MediaAssetRepository(scope.Context);

        await Assert.ThrowsAsync<ArgumentException>(
            () => repository.GetByContentAsync(Guid.Empty));
    }

    [Fact]
    public async Task GetByContentAsync_WithNoMatchingAssets_ReturnsEmptyCollection()
    {
        // Arrange
        await using var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new MediaAssetRepository(scope.Context);

        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            $"empty-assets-{Guid.NewGuid():N}@example.com",
            "Empty Assets Test User",
            now);

        var workspace = Workspace.CreateBusiness(
            "Empty Assets Test Workspace",
            user.Id,
            now);

        scope.Context.Users.Add(user);
        scope.Context.Workspaces.Add(workspace);

        var content = Content.Create(
            workspace.Id,
            user.Id,
            "Content Without Assets",
            null,
            ContentSource.Uploaded,
            ContentType.Video,
            now);

        scope.Context.Contents.Add(content);
        await scope.Context.SaveChangesAsync();

        // Act
        var result = await repository.GetByContentAsync(content.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result);
    }


    [Fact]
    public async Task GetByContentAsync_DoesNotTrackReturnedEntities()
    {
        // Arrange
        await using var fixture = new PostgreSqlDatabaseFixture();
        await fixture.InitializeAsync();

        await using var scope = await fixture.CreateTestScopeAsync();

        var repository = new MediaAssetRepository(scope.Context);

        var now = DateTimeOffset.UtcNow;

        var user = User.Create(
            $"asset-tracking-{Guid.NewGuid():N}@example.com",
            "Asset Tracking Test User",
            now);

        var workspace = Workspace.CreateBusiness(
            "Asset Tracking Test Workspace",
            user.Id,
            now);

        scope.Context.Users.Add(user);
        scope.Context.Workspaces.Add(workspace);

        var content = Content.Create(
            workspace.Id,
            user.Id,
            "Asset Tracking Video",
            null,
            ContentSource.Uploaded,
            ContentType.Video,
            now);

        scope.Context.Contents.Add(content);

        var mediaAsset = MediaAsset.Create(
            content.Id,
            MediaAssetType.Original,
            ContentType.Video,
            true,
            StorageProvider.Local,
            $"test/{Guid.NewGuid():N}/tracking.mp4",
            "tracking.mp4",
            "video/mp4",
            1024,
            now);

        await repository.AddAsync(mediaAsset);
        await scope.Context.SaveChangesAsync();

        // Act
        var results = await repository.GetByContentAsync(content.Id);

        // Assert
        var retrievedAsset = Assert.Single(results);

        Assert.Equal(mediaAsset.Id, retrievedAsset.Id);

        Assert.Equal(
            Microsoft.EntityFrameworkCore.EntityState.Detached,
            scope.Context.Entry(retrievedAsset).State);
    }
}
