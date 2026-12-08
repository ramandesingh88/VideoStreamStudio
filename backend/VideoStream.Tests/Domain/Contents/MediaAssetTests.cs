
using VideoStream.Domain.Contents;

namespace VideoStream.Tests.Domain.Contents;

public class MediaAssetTests
{
    private readonly Guid _contentId = Guid.NewGuid();

    private readonly DateTimeOffset _createdAt =
        new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    private MediaAsset CreateAsset()
    {
        return MediaAsset.Create(
            _contentId,
            MediaAssetType.Original,
            ContentType.Video,
            true,
            StorageProvider.AmazonS3,
            "videos/product-001/original.mp4",
            "original.mp4",
            "video/mp4",
            1024,
            _createdAt);
    }

    private MediaAsset CreateProcessingAsset()
    {
        var asset = CreateAsset();
        asset.StartProcessing(_createdAt.AddMinutes(1));
        return asset;
    }

    [Fact]
    public void Create_WithValidData_CreatesUploadingAsset()
    {
        var asset = CreateAsset();

        Assert.NotEqual(Guid.Empty, asset.Id);
        Assert.Equal(_contentId, asset.ContentId);
        Assert.Equal(MediaAssetType.Original, asset.AssetType);
        Assert.Equal(ContentType.Video, asset.MediaType);
        Assert.Equal(StorageProvider.AmazonS3, asset.StorageProvider);
        Assert.Equal("videos/product-001/original.mp4", asset.StorageKey);
        Assert.Equal("original.mp4", asset.FileName);
        Assert.Equal("video/mp4", asset.MimeType);
        Assert.Equal(1024, asset.FileSizeBytes);
        Assert.Equal(MediaAssetStatus.Uploading, asset.Status);
        Assert.Equal(_createdAt, asset.CreatedAtUtc);
        Assert.Null(asset.UpdatedAtUtc);
    }

    [Fact]
    public void Create_WithEmptyContentId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            MediaAsset.Create(
                Guid.Empty,
                MediaAssetType.Original,
                ContentType.Video,
                true,
                StorageProvider.AmazonS3,
                "videos/original.mp4",
                "original.mp4",
                "video/mp4",
                1024,
                _createdAt));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Create_WithInvalidStorageKey_ThrowsArgumentException(
        string? storageKey)
    {
        Assert.Throws<ArgumentException>(() =>
            MediaAsset.Create(
                _contentId,
                MediaAssetType.Original,
                ContentType.Video,
                true,
                StorageProvider.AmazonS3,
                storageKey!,
                "original.mp4",
                "video/mp4",
                1024,
                _createdAt));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Create_WithInvalidFileName_ThrowsArgumentException(
        string? fileName)
    {
        Assert.Throws<ArgumentException>(() =>
            MediaAsset.Create(
                _contentId,
                MediaAssetType.Original,
                ContentType.Video,
                true,
                StorageProvider.AmazonS3,
                "videos/original.mp4",
                fileName!,
                "video/mp4",
                1024,
                _createdAt));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Create_WithInvalidMimeType_ThrowsArgumentException(
        string? mimeType)
    {
        Assert.Throws<ArgumentException>(() =>
            MediaAsset.Create(
                _contentId,
                MediaAssetType.Original,
                ContentType.Video,
                true,
                StorageProvider.AmazonS3,
                "videos/original.mp4",
                "original.mp4",
                mimeType!,
                1024,
                _createdAt));
    }

    [Fact]
    public void Create_WithNegativeFileSize_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MediaAsset.Create(
                _contentId,
                MediaAssetType.Original,
                ContentType.Video,
                true,
                StorageProvider.AmazonS3,
                "videos/original.mp4",
                "original.mp4",
                "video/mp4",
                -1,
                _createdAt));
    }

    [Fact]
    public void Create_WithInvalidAssetType_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            MediaAsset.Create(
                _contentId,
                (MediaAssetType)999,
                ContentType.Video,
                true,
                StorageProvider.AmazonS3,
                "videos/original.mp4",
                "original.mp4",
                "video/mp4",
                1024,
                _createdAt));
    }

    [Fact]
    public void Create_WithInvalidMediaType_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            MediaAsset.Create(
                _contentId,
                MediaAssetType.Original,
                (ContentType)999,
                true,
                StorageProvider.AmazonS3,
                "videos/original.mp4",
                "original.mp4",
                "video/mp4",
                1024,
                _createdAt));
    }

    [Fact]
    public void Create_WithInvalidStorageProvider_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            MediaAsset.Create(
                _contentId,
                MediaAssetType.Original,
                ContentType.Video,
                true,
                (StorageProvider)999,
                "videos/original.mp4",
                "original.mp4",
                "video/mp4",
                1024,
                _createdAt));
    }

    [Theory]
    [InlineData(MediaAssetType.Thumbnail, ContentType.Video)]
    [InlineData(MediaAssetType.AudioTrack, ContentType.Video)]
    [InlineData(MediaAssetType.Original, ContentType.Image)]
    [InlineData(MediaAssetType.VideoRendition, ContentType.Audio)]
    [InlineData(MediaAssetType.Preview, ContentType.Image)]
    public void Create_WithIncompatibleAssetAndMediaTypes_ThrowsArgumentException(
        MediaAssetType assetType,
        ContentType mediaType)
    {
        Assert.Throws<ArgumentException>(() =>
            MediaAsset.Create(
                _contentId,
                assetType,
                mediaType,
                true,
                StorageProvider.AmazonS3,
                "assets/file",
                "file.bin",
                "application/octet-stream",
                1024,
                _createdAt));
    }

    [Fact]
    public void Create_ThumbnailWithImageType_CreatesSuccessfully()
    {
        var asset = MediaAsset.Create(
            _contentId,
            MediaAssetType.Thumbnail,
            ContentType.Image,
            true,
            StorageProvider.AmazonS3,
            "images/thumbnail.jpg",
            "thumbnail.jpg",
            "image/jpeg",
            512,
            _createdAt);

        Assert.Equal(MediaAssetType.Thumbnail, asset.AssetType);
        Assert.Equal(ContentType.Image, asset.MediaType);
    }

    [Fact]
    public void Create_WithWhitespaceAroundValues_TrimsValues()
    {
        var asset = MediaAsset.Create(
            _contentId,
            MediaAssetType.Original,
            ContentType.Video,
            true,
            StorageProvider.AmazonS3,
            " videos/original.mp4 ",
            " original.mp4 ",
            " VIDEO/MP4 ",
            1024,
            _createdAt);

        Assert.Equal("videos/original.mp4", asset.StorageKey);
        Assert.Equal("original.mp4", asset.FileName);
        Assert.Equal("video/mp4", asset.MimeType);
    }

    [Fact]
    public void StartProcessing_FromUploading_ChangesStatusToProcessing()
    {
        var asset = CreateAsset();
        var processingTime = _createdAt.AddMinutes(1);

        asset.StartProcessing(processingTime);

        Assert.Equal(MediaAssetStatus.Processing, asset.Status);
        Assert.Equal(processingTime, asset.UpdatedAtUtc);
    }

    [Fact]
    public void StartProcessing_FromFailed_AllowsRetry()
    {
        var asset = CreateProcessingAsset();

        asset.MarkFailed(_createdAt.AddMinutes(2));
        asset.StartProcessing(_createdAt.AddMinutes(3));

        Assert.Equal(MediaAssetStatus.Processing, asset.Status);
    }

    [Theory]
    [InlineData(MediaAssetStatus.Processing)]
    [InlineData(MediaAssetStatus.Ready)]
    [InlineData(MediaAssetStatus.Archived)]
    public void StartProcessing_FromInvalidStatus_ThrowsInvalidOperationException(
        MediaAssetStatus status)
    {
        var asset = CreateAsset();

        if (status == MediaAssetStatus.Processing)
            asset.StartProcessing(_createdAt.AddMinutes(1));

        if (status == MediaAssetStatus.Ready)
        {
            asset.StartProcessing(_createdAt.AddMinutes(1));
            asset.MarkReady(_createdAt.AddMinutes(2));
        }

        if (status == MediaAssetStatus.Archived)
            asset.Archive(_createdAt.AddMinutes(1));

        Assert.Throws<InvalidOperationException>(() =>
            asset.StartProcessing(_createdAt.AddMinutes(3)));
    }

    [Fact]
    public void MarkReady_FromProcessing_ChangesStatusToReady()
    {
        var asset = CreateProcessingAsset();
        var completedAt = _createdAt.AddMinutes(2);

        asset.MarkReady(completedAt);

        Assert.Equal(MediaAssetStatus.Ready, asset.Status);
        Assert.Equal(completedAt, asset.UpdatedAtUtc);
    }

    [Fact]
    public void MarkReady_FromUploading_ThrowsInvalidOperationException()
    {
        var asset = CreateAsset();

        Assert.Throws<InvalidOperationException>(() =>
            asset.MarkReady(_createdAt.AddMinutes(1)));
    }

    [Fact]
    public void MarkFailed_FromProcessing_ChangesStatusToFailed()
    {
        var asset = CreateProcessingAsset();
        var failedAt = _createdAt.AddMinutes(2);

        asset.MarkFailed(failedAt);

        Assert.Equal(MediaAssetStatus.Failed, asset.Status);
        Assert.Equal(failedAt, asset.UpdatedAtUtc);
    }

    [Fact]
    public void MarkFailed_FromUploading_ThrowsInvalidOperationException()
    {
        var asset = CreateAsset();

        Assert.Throws<InvalidOperationException>(() =>
            asset.MarkFailed(_createdAt.AddMinutes(1)));
    }

    [Fact]
    public void UpdateStorageMetadata_WithValidValues_UpdatesMetadata()
    {
        var asset = CreateAsset();
        var updatedAt = _createdAt.AddMinutes(1);

        asset.UpdateStorageMetadata(
            "videos/product-001/1080p.mp4",
            "1080p.mp4",
            "VIDEO/MP4",
            2048,
            updatedAt);

        Assert.Equal("videos/product-001/1080p.mp4", asset.StorageKey);
        Assert.Equal("1080p.mp4", asset.FileName);
        Assert.Equal("video/mp4", asset.MimeType);
        Assert.Equal(2048, asset.FileSizeBytes);
        Assert.Equal(updatedAt, asset.UpdatedAtUtc);
    }

    [Fact]
    public void UpdateStorageMetadata_WithSameValues_DoesNotUpdateTimestamp()
    {
        var asset = CreateAsset();

        asset.UpdateStorageMetadata(
            "videos/product-001/original.mp4",
            "original.mp4",
            "video/mp4",
            1024,
            _createdAt.AddMinutes(1));

        Assert.Null(asset.UpdatedAtUtc);
    }

    [Fact]
    public void UpdateStorageMetadata_WithNegativeFileSize_ThrowsArgumentOutOfRangeException()
    {
        var asset = CreateAsset();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            asset.UpdateStorageMetadata(
                "videos/original.mp4",
                "original.mp4",
                "video/mp4",
                -1,
                _createdAt.AddMinutes(1)));
    }

    [Fact]
    public void Archive_ChangesStatusToArchived()
    {
        var asset = CreateAsset();
        var archivedAt = _createdAt.AddMinutes(1);

        asset.Archive(archivedAt);

        Assert.Equal(MediaAssetStatus.Archived, asset.Status);
        Assert.Equal(archivedAt, asset.UpdatedAtUtc);
    }

    [Fact]
    public void Archive_WhenAlreadyArchived_IsIdempotent()
    {
        var asset = CreateAsset();

        asset.Archive(_createdAt.AddMinutes(1));
        var originalUpdatedAt = asset.UpdatedAtUtc;

        asset.Archive(_createdAt.AddMinutes(2));

        Assert.Equal(MediaAssetStatus.Archived, asset.Status);
        Assert.Equal(originalUpdatedAt, asset.UpdatedAtUtc);
    }

    [Fact]
    public void UpdateStorageMetadata_WhenArchived_ThrowsInvalidOperationException()
    {
        var asset = CreateAsset();

        asset.Archive(_createdAt.AddMinutes(1));

        Assert.Throws<InvalidOperationException>(() =>
            asset.UpdateStorageMetadata(
                "videos/updated.mp4",
                "updated.mp4",
                "video/mp4",
                2048,
                _createdAt.AddMinutes(2)));
    }

    [Fact]
    public void MarkReady_WithEarlierTimestamp_ThrowsArgumentException()
    {
        var asset = CreateProcessingAsset();

        Assert.Throws<ArgumentException>(() =>
            asset.MarkReady(_createdAt));
    }


    [Fact]
    public void Create_WithRequiredAsset_SetsRequiredForContentReadiness()
    {
        var asset = MediaAsset.Create(
            _contentId,
            MediaAssetType.Original,
            ContentType.Video,
            true,
            StorageProvider.AmazonS3,
            "videos/product-001/original.mp4",
            "original.mp4",
            "video/mp4",
            1024,
            _createdAt);

        Assert.True(asset.IsRequiredForContentReadiness);
    }

    [Fact]
    public void Create_WithOptionalAsset_SetsNotRequiredForContentReadiness()
    {
        var asset = MediaAsset.Create(
            _contentId,
            MediaAssetType.Thumbnail,
            ContentType.Image,
            false,
            StorageProvider.AmazonS3,
            "images/product-001/thumbnail.jpg",
            "thumbnail.jpg",
            "image/jpeg",
            512,
            _createdAt);

        Assert.False(asset.IsRequiredForContentReadiness);
    }
}
