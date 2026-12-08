
using VideoStream.Application.Contents;
using VideoStream.Domain.Contents;

namespace VideoStream.Tests.Application.Content;

public class ContentReadinessEvaluatorTests
{
    [Fact]
    public void Evaluate_WhenMediaAssetsIsNull_ThrowsArgumentNullException()
    {
        Action act = () =>
        {
            ContentReadinessEvaluator.Evaluate(null!);
        };

        // Assert
        Assert.Throws<ArgumentNullException>(act);
    }

    [Fact]
    public void Evaluate_WhenNoAssetsExist_ReturnsProcessing()
    {
        // Arrange
        var assets = Array.Empty<MediaAsset>();

        // Act
        var result = ContentReadinessEvaluator.Evaluate(assets);

        // Assert
        Assert.Equal(ContentStatus.Processing, result);
    }

    [Fact]
    public void Evaluate_WhenOnlyOptionalAssetsExist_ReturnsProcessing()
    {
        // Arrange
        var assets = new[]
        {
            CreateAsset(isRequired: false)
        };

        // Act
        var result = ContentReadinessEvaluator.Evaluate(assets);

        // Assert
        Assert.Equal(ContentStatus.Processing, result);
    }

    [Fact]
    public void Evaluate_WhenAllRequiredAssetsAreReady_ReturnsReady()
    {
        // Arrange
        var assets = new[]
        {
            CreateReadyAsset(isRequired: true),
            CreateReadyAsset(isRequired: true)
        };

        // Act
        var result = ContentReadinessEvaluator.Evaluate(assets);

        // Assert
        Assert.Equal(ContentStatus.Ready, result);
    }

    [Fact]
    public void Evaluate_WhenAnyRequiredAssetHasFailed_ReturnsFailed()
    {
        // Arrange
        var assets = new[]
        {
            CreateReadyAsset(isRequired: true),
            CreateFailedAsset(isRequired: true)
        };

        // Act
        var result = ContentReadinessEvaluator.Evaluate(assets);

        // Assert
        Assert.Equal(ContentStatus.Failed, result);
    }

    [Fact]
    public void Evaluate_WhenRequiredAssetIsArchived_ReturnsFailed()
    {
        // Arrange
        var assets = new[]
        {
            CreateReadyAsset(isRequired: true),
            CreateArchivedAsset(isRequired: true)
        };

        // Act
        var result = ContentReadinessEvaluator.Evaluate(assets);

        // Assert
        Assert.Equal(ContentStatus.Failed, result);
    }

    [Fact]
    public void Evaluate_WhenRequiredAssetIsUploading_ReturnsProcessing()
    {
        // Arrange
        var assets = new[]
        {
            CreateAsset(isRequired: true)
        };

        // Act
        var result = ContentReadinessEvaluator.Evaluate(assets);

        // Assert
        Assert.Equal(ContentStatus.Processing, result);
    }

    [Fact]
    public void Evaluate_WhenRequiredAssetIsProcessing_ReturnsProcessing()
    {
        // Arrange
        var assets = new[]
        {
            CreateProcessingAsset(isRequired: true)
        };

        // Act
        var result = ContentReadinessEvaluator.Evaluate(assets);

        // Assert
        Assert.Equal(ContentStatus.Processing, result);
    }

    [Fact]
    public void Evaluate_WhenRequiredAssetsHaveMixedReadyAndProcessingStatuses_ReturnsProcessing()
    {
        // Arrange
        var assets = new[]
        {
            CreateReadyAsset(isRequired: true),
            CreateProcessingAsset(isRequired: true)
        };

        // Act
        var result = ContentReadinessEvaluator.Evaluate(assets);

        // Assert
        Assert.Equal(ContentStatus.Processing, result);
    }

    [Fact]
    public void Evaluate_WhenOptionalAssetHasFailedAndRequiredAssetsAreReady_ReturnsReady()
    {
        // Arrange
        var assets = new[]
        {
            CreateReadyAsset(isRequired: true),
            CreateFailedAsset(isRequired: false)
        };

        // Act
        var result = ContentReadinessEvaluator.Evaluate(assets);

        // Assert
        Assert.Equal(ContentStatus.Ready, result);
    }

    [Fact]
    public void Evaluate_WhenOptionalAssetIsArchivedAndRequiredAssetsAreReady_ReturnsReady()
    {
        // Arrange
        var assets = new[]
        {
            CreateReadyAsset(isRequired: true),
            CreateArchivedAsset(isRequired: false)
        };

        // Act
        var result = ContentReadinessEvaluator.Evaluate(assets);

        // Assert
        Assert.Equal(ContentStatus.Ready, result);
    }

    private static MediaAsset CreateAsset(bool isRequired)
    {
        return MediaAsset.Create(
            contentId: Guid.NewGuid(),
            assetType: MediaAssetType.Original,
            storageProvider: StorageProvider.Local,
            storageKey: $"content/{Guid.NewGuid()}/original.mp4",
            fileName: "original.mp4",
            mimetype: "video/mp4",
            fileSizeBytes: 1024,
            mediaType: ContentType.Video,
            isRequiredForContentReadiness: isRequired,
            createdAtUtc: DateTimeOffset.UtcNow);
    }

    private static MediaAsset CreateProcessingAsset(bool isRequired)
    {
        var asset = CreateAsset(isRequired);
        asset.StartProcessing(DateTimeOffset.UtcNow.AddSeconds(1));
        return asset;
    }

    private static MediaAsset CreateReadyAsset(bool isRequired)
    {
        var asset = CreateProcessingAsset(isRequired);
        asset.MarkReady(DateTimeOffset.UtcNow.AddSeconds(2));
        return asset;
    }

    private static MediaAsset CreateFailedAsset(bool isRequired)
    {
        var asset = CreateProcessingAsset(isRequired);
        asset.MarkFailed(DateTimeOffset.UtcNow.AddSeconds(2));
        return asset;
    }

    private static MediaAsset CreateArchivedAsset(bool isRequired)
    {
        var asset = CreateAsset(isRequired);
        asset.Archive(DateTimeOffset.UtcNow.AddSeconds(1));
        return asset;
    }
}
