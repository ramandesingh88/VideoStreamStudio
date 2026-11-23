
using ContentEntity = VideoStream.Domain.Content.Content;
using VideoStream.Domain.Content;

namespace VideoStream.Tests.Domain.Content;

public class ContentTests
{
    private readonly Guid _workspaceId = Guid.NewGuid();
    private readonly Guid _createdByUserId = Guid.NewGuid();

    private readonly DateTimeOffset _createdAt =
        new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_WithValidData_CreatesDraftContent()
    {
        var content = CreateContent();

        Assert.Equal(_workspaceId, content.WorkspaceId);
        Assert.Equal(_createdByUserId, content.CreatedByUserId);
        Assert.Equal("Product Video", content.Title);
        Assert.Equal("Product demonstration video", content.Description);
        Assert.Equal(ContentSource.AiGenerated, content.Source);
        Assert.Equal(ContentType.Video, content.Type);
        Assert.Equal(ContentStatus.Draft, content.Status);
        Assert.Equal(_createdAt, content.CreatedAtUtc);
        Assert.Null(content.UpdatedAtUtc);
    }

    [Fact]
    public void Create_WithEmptyWorkspaceId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            ContentEntity.Create(
                Guid.Empty,
                _createdByUserId,
                "Product Video",
                null,
                ContentSource.Uploaded,
                ContentType.Video,
                _createdAt));



        Assert.Throws<ArgumentException>(() =>
            ContentEntity.Create(
                Guid.Empty,
                _createdByUserId,
                "Product Video",
                null,
                ContentSource.Uploaded,
                ContentType.Video,
                _createdAt));
    }

    [Fact]
    public void Create_WithEmptyCreatorUserId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            ContentEntity.Create(
                _workspaceId,
                Guid.Empty,
                "Product Video",
                null,
                ContentSource.Uploaded,
                ContentType.Video,
                _createdAt));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("A")]
    public void Create_WithInvalidTitle_ThrowsArgumentException(string? title)
    {
        Assert.Throws<ArgumentException>(() =>
            ContentEntity.Create(
                _workspaceId,
                _createdByUserId,
                title!,
                null,
                ContentSource.Uploaded,
                ContentType.Video,
                _createdAt));
    }

    [Fact]
    public void Create_WithTitleExceeding200Characters_ThrowsArgumentException()
    {
        var title = new string('A', 201);

        Assert.Throws<ArgumentException>(() =>
            ContentEntity.Create(
                _workspaceId,
                _createdByUserId,
                title,
                null,
                ContentSource.Uploaded,
                ContentType.Video,
                _createdAt));
    }

    [Fact]
    public void Create_WithWhitespaceInTitle_TrimsTitle()
    {
        var content = ContentEntity.Create(
            _workspaceId,
            _createdByUserId,
            "  Product Video  ",
            null,
            ContentSource.Uploaded,
            ContentType.Video,
            _createdAt);

        Assert.Equal("Product Video", content.Title);
    }

    [Fact]
    public void Create_WithNullDescription_AllowsNullDescription()
    {
        var content = ContentEntity.Create(
            _workspaceId,
            _createdByUserId,
            "Product Video",
            null,
            ContentSource.Uploaded,
            ContentType.Video,
            _createdAt);

        Assert.Null(content.Description);
    }

    [Fact]
    public void Create_WithBlankDescription_NormalizesToEmptyString()
    {
        var content = ContentEntity.Create(   
            _workspaceId,
            _createdByUserId,
            "Product Video",
            "   ",
            ContentSource.Uploaded,
            ContentType.Video,
            _createdAt);

        Assert.Equal(string.Empty, content.Description);
    }

    [Fact]
    public void Create_WithDescriptionExceeding2000Characters_ThrowsArgumentException()
    {
        var description = new string('A', 2001);

        Assert.Throws<ArgumentException>(() =>
            ContentEntity.Create(
                _workspaceId,
                _createdByUserId,
                "Product Video",
                description,
                ContentSource.Uploaded,
                ContentType.Video,
                _createdAt));
    }

    [Fact]
    public void Create_WithInvalidSource_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            ContentEntity.Create(
                _workspaceId,
                _createdByUserId,
                "Product Video",
                null,
                (ContentSource)999,
                ContentType.Video,
                _createdAt));
    }

    [Fact]
    public void Create_WithInvalidType_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            ContentEntity.Create(
                _workspaceId,
                _createdByUserId,
                "Product Video",
                null,
                ContentSource.Uploaded,
                (ContentType)999,
                _createdAt));
    }

    [Fact]
    public void Create_WithLiveStreamRecordingAndNonVideoType_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            ContentEntity.Create(
                _workspaceId,
                _createdByUserId,
                "Livestream Recording",
                null,
                ContentSource.LiveStreamRecording,
                ContentType.Audio,
                _createdAt));
    }

    [Fact]
    public void UpdateDetails_WithValidData_UpdatesContent()
    {
        var content = CreateContent();
        var updatedAt = _createdAt.AddMinutes(10);

        content.UpdateDetails(
            "Updated Product Video",
            "Updated description",
            updatedAt);

        Assert.Equal("Updated Product Video", content.Title);
        Assert.Equal("Updated description", content.Description);
        Assert.Equal(updatedAt, content.UpdatedAtUtc);
    }

    [Fact]
    public void UpdateDetails_WithSameValues_DoesNotUpdateTimestamp()
    {
        var content = CreateContent();

        content.UpdateDetails(
            "Product Video",
            "Product demonstration video",
            _createdAt.AddMinutes(10));

        Assert.Null(content.UpdatedAtUtc);
    }

    [Fact]
    public void StartProcessing_WhenDraft_ChangesStatusToProcessing()
    {
        var content = CreateContent();
        var processingAt = _createdAt.AddMinutes(10);

        content.StartProcessing(processingAt);

        Assert.Equal(ContentStatus.Processing, content.Status);
        Assert.Equal(processingAt, content.UpdatedAtUtc);
    }

    [Fact]
    public void StartProcessing_WhenFailed_AllowsRetry()
    {
        var content = CreateProcessingContent();

        content.MarkFailed(_createdAt.AddMinutes(10));

        var retryAt = _createdAt.AddMinutes(20);
        content.StartProcessing(retryAt);

        Assert.Equal(ContentStatus.Processing, content.Status);
        Assert.Equal(retryAt, content.UpdatedAtUtc);
    }

    [Fact]
    public void StartProcessing_WhenReady_ThrowsInvalidOperationException()
    {
        var content = CreateProcessingContent();
        content.MarkReady(_createdAt.AddMinutes(10));

        Assert.Throws<InvalidOperationException>(() =>
            content.StartProcessing(_createdAt.AddMinutes(20)));
    }

    [Fact]
    public void MarkReady_WhenProcessing_ChangesStatusToReady()
    {
        var content = CreateProcessingContent();
        var completedAt = _createdAt.AddMinutes(10);

        content.MarkReady(completedAt);

        Assert.Equal(ContentStatus.Ready, content.Status);
        Assert.Equal(completedAt, content.UpdatedAtUtc);
    }

    [Fact]
    public void MarkReady_WhenNotProcessing_ThrowsInvalidOperationException()
    {
        var content = CreateContent();

        Assert.Throws<InvalidOperationException>(() =>
            content.MarkReady(_createdAt.AddMinutes(10)));
    }

    [Fact]
    public void MarkFailed_WhenProcessing_ChangesStatusToFailed()
    {
        var content = CreateProcessingContent();
        var failedAt = _createdAt.AddMinutes(10);

        content.MarkFailed(failedAt);

        Assert.Equal(ContentStatus.Failed, content.Status);
        Assert.Equal(failedAt, content.UpdatedAtUtc);
    }

    [Fact]
    public void MarkFailed_WhenNotProcessing_ThrowsInvalidOperationException()
    {
        var content = CreateContent();

        Assert.Throws<InvalidOperationException>(() =>
            content.MarkFailed(_createdAt.AddMinutes(10)));
    }

    [Fact]
    public void Archive_WhenDraft_ArchivesContent()
    {
        var content = CreateContent();
        var archivedAt = _createdAt.AddMinutes(10);

        content.Archive(archivedAt);

        Assert.Equal(ContentStatus.Archived, content.Status);
        Assert.Equal(archivedAt, content.UpdatedAtUtc);
    }

    [Fact]
    public void Archive_WhenAlreadyArchived_DoesNotUpdateTimestamp()
    {
        var content = CreateContent();
        content.Archive(_createdAt.AddMinutes(10));

        var originalUpdatedAt = content.UpdatedAtUtc;

        content.Archive(_createdAt.AddMinutes(20));

        Assert.Equal(ContentStatus.Archived, content.Status);
        Assert.Equal(originalUpdatedAt, content.UpdatedAtUtc);
    }

    [Fact]
    public void UpdateDetails_WhenArchived_ThrowsInvalidOperationException()
    {
        var content = CreateContent();
        content.Archive(_createdAt.AddMinutes(10));

        Assert.Throws<InvalidOperationException>(() =>
            content.UpdateDetails(
                "Updated Product Video",    
                null,
                _createdAt.AddMinutes(20)));
    }

    [Fact]
    public void StartProcessing_WhenArchived_ThrowsInvalidOperationException()
    {
        var content = CreateContent();
        content.Archive(_createdAt.AddMinutes(10));

        Assert.Throws<InvalidOperationException>(() =>
            content.StartProcessing(_createdAt.AddMinutes(20)));
    }

    [Fact]
    public void MarkReady_WithEarlierTimestamp_ThrowsArgumentException()
    {
        var content = CreateProcessingContent();

        Assert.Throws<ArgumentException>(() =>
            content.MarkReady(_createdAt.AddSeconds(-1)));
    }

    [Fact]
    public void UpdateDetails_WithEarlierTimestamp_ThrowsArgumentException()
    {
        var content = CreateContent();

        Assert.Throws<ArgumentException>(() =>
            content.UpdateDetails(
                "Updated Product Video",
                null,
                _createdAt.AddSeconds(-1)));
    }

    private ContentEntity CreateContent()
    {
        return ContentEntity.Create(
            _workspaceId,
            _createdByUserId,
            "Product Video",
            "Product demonstration video",
            ContentSource.AiGenerated,
            ContentType.Video,
            _createdAt);
    }

    private ContentEntity CreateProcessingContent()
    {
        var content = CreateContent();
        content.StartProcessing(_createdAt.AddMinutes(1));
        return content;
    }
}
