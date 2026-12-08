using System;
using VideoStream.Domain.Channels;

namespace VideoStream.Tests.Domain.Channels;

public class ChannelTests
{
    private readonly Guid _workspaceId = Guid.NewGuid();
    private readonly Guid _createdByUserId = Guid.NewGuid();

    private readonly DateTimeOffset _createdAt =
        new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_WithValidData_CreatesDraftChannel()
    {
        var channel = CreateChannel();

        Assert.Equal(_workspaceId, channel.WorkspaceId);
        Assert.Equal(_createdByUserId, channel.CreatedByUserId);
        Assert.Equal("ABC Electronics", channel.Name);
        Assert.Equal("abc-electronics", channel.Handle);
        Assert.Equal("Electronics and gadgets", channel.Description);
        Assert.Equal(ChannelStatus.Draft, channel.Status);
        Assert.Equal(_createdAt, channel.CreatedAtUtc);
        Assert.Null(channel.UpdatedAtUtc);
    }

    [Fact]
    public void Create_WithEmptyWorkspaceId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            Channel.Create(
                Guid.Empty,
                _createdByUserId,
                "ABC Electronics",
                "abc-electronics",
                null,
                _createdAt));
    }

    [Fact]
    public void Create_WithEmptyCreatorUserId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            Channel.Create(
                _workspaceId,
                Guid.Empty,
                "ABC Electronics",
                "abc-electronics",
                null,
                _createdAt));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("A")]
    public void Create_WithInvalidName_ThrowsArgumentException(string? name)
    {
        Assert.Throws<ArgumentException>(() =>
            Channel.Create(
                _workspaceId,
                _createdByUserId,
                name!,
                "abc-electronics",
                null,
                _createdAt));
    }

    [Fact]
    public void Create_WithNameExceeding100Characters_ThrowsArgumentException()
    {
        var name = new string('A', 101);

        Assert.Throws<ArgumentException>(() =>
            Channel.Create(
                _workspaceId,
                _createdByUserId,
                name,
                "abc-electronics",
                null,
                _createdAt));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("ab")]
    public void Create_WithInvalidHandle_ThrowsArgumentException(string? handle)
    {
        Assert.Throws<ArgumentException>(() =>
            Channel.Create(
                _workspaceId,
                _createdByUserId,
                "ABC Electronics",
                handle!,
                null,
                _createdAt));
    }

    [Theory]
    [InlineData("-electronics")]
    [InlineData("electronics-")]
    [InlineData("abc--electronics")]
    [InlineData("abc_electronics")]
    [InlineData("abc electronics")]
    [InlineData("abc.electronics")]
    [InlineData("électronics")]
    public void Create_WithInvalidHandleFormat_ThrowsArgumentException(string handle)
    {
        Assert.Throws<ArgumentException>(() =>
            Channel.Create(
                _workspaceId,
                _createdByUserId,
                "ABC Electronics",
                handle,
                null,
                _createdAt));
    }

    [Fact]
    public void Create_WithHandleExceeding50Characters_ThrowsArgumentException()
    {
        var handle = new string('a', 51);

        Assert.Throws<ArgumentException>(() =>
            Channel.Create(
                _workspaceId,
                _createdByUserId,
                "ABC Electronics",
                handle,
                null,
                _createdAt));
    }

    [Fact]
    public void Create_WithUppercaseHandle_NormalizesToLowercase()
    {
        var channel = Channel.Create(
            _workspaceId,
            _createdByUserId,
            "ABC Electronics",
            "ABC-ELECTRONICS",
            null,
            _createdAt);

        Assert.Equal("abc-electronics", channel.Handle);
    }

    [Fact]
    public void Create_WithNameContainingWhitespace_TrimsName()
    {
        var channel = Channel.Create(
            _workspaceId,
            _createdByUserId,
            "  ABC Electronics  ",
            "abc-electronics",
            null,
            _createdAt);

        Assert.Equal("ABC Electronics", channel.Name);
    }

    [Fact]
    public void Create_WithNullDescription_AllowsNullDescription()
    {
        var channel = Channel.Create(
            _workspaceId,
            _createdByUserId,
            "ABC Electronics",
            "abc-electronics",
            null,
            _createdAt);

        Assert.Null(channel.Description);
    }

    [Fact]
    public void Create_WithBlankDescription_NormalizesToNull()
    {
        var channel = Channel.Create(
            _workspaceId,
            _createdByUserId,
            "ABC Electronics",
            "abc-electronics",
            "   ",
            _createdAt);

        Assert.Null(channel.Description);
    }

    [Fact]
    public void Create_WithDescriptionExceeding1000Characters_ThrowsArgumentException()
    {
        var description = new string('A', 1001);

        Assert.Throws<ArgumentException>(() =>
            Channel.Create(
                _workspaceId,
                _createdByUserId,
                "ABC Electronics",
                "abc-electronics",
                description,
                _createdAt));
    }

    [Fact]
    public void UpdateDetails_WithValidData_UpdatesChannelDetails()
    {
        var channel = CreateChannel();
        var updatedAt = _createdAt.AddMinutes(10);

        channel.UpdateDetails(
            "ABC Fashion",
            "abc-fashion",
            "Fashion and lifestyle",
            updatedAt);

        Assert.Equal("ABC Fashion", channel.Name);
        Assert.Equal("abc-fashion", channel.Handle);
        Assert.Equal("Fashion and lifestyle", channel.Description);
        Assert.Equal(updatedAt, channel.UpdatedAtUtc);
    }

    [Fact]
    public void UpdateDetails_WithSameValues_DoesNotUpdateTimestamp()
    {
        var channel = CreateChannel();

        channel.UpdateDetails(
            "ABC Electronics",
            "abc-electronics",
            "Electronics and gadgets",
            _createdAt.AddMinutes(10));

        Assert.Null(channel.UpdatedAtUtc);
    }

    [Fact]
    public void UpdateDetails_WithUppercaseHandle_NormalizesHandle()
    {
        var channel = CreateChannel();

        channel.UpdateDetails(
            "ABC Electronics",
            "ABC-ELECTRONICS-INDIA",
            "Electronics and gadgets",
            _createdAt.AddMinutes(10));

        Assert.Equal("abc-electronics-india", channel.Handle);
    }

    [Fact]
    public void UpdateDetails_WithInvalidHandle_ThrowsArgumentException()
    {
        var channel = CreateChannel();

        Assert.Throws<ArgumentException>(() =>
            channel.UpdateDetails(
                "ABC Electronics",
                "invalid_handle",
                "Electronics and gadgets",
                _createdAt.AddMinutes(10)));
    }

    [Fact]
    public void UpdateBranding_WithValidUrls_UpdatesBranding()
    {
        var channel = CreateChannel();
        var updatedAt = _createdAt.AddMinutes(10);

        channel.UpdateBranding(
            "https://example.com/avatar.png",
            "https://example.com/banner.png",
            updatedAt);

        Assert.Equal(
            "https://example.com/avatar.png",
            channel.AvatarUrl);

        Assert.Equal(
            "https://example.com/banner.png",
            channel.BannerUrl);

        Assert.Equal(updatedAt, channel.UpdatedAtUtc);
    }

    [Fact]
    public void UpdateBranding_WithNullUrls_ClearsBranding()
    {
        var channel = CreateChannel();

        channel.UpdateBranding(
            "https://example.com/avatar.png",
            "https://example.com/banner.png",
            _createdAt.AddMinutes(10));

        channel.UpdateBranding(
            null,
            null,
            _createdAt.AddMinutes(20));

        Assert.Null(channel.AvatarUrl);
        Assert.Null(channel.BannerUrl);
    }

    [Theory]
    [InlineData("invalid-url")]
    [InlineData("ftp://example.com/avatar.png")]
    [InlineData("file:///avatar.png")]
    public void UpdateBranding_WithInvalidAvatarUrl_ThrowsArgumentException(string url)
    {
        var channel = CreateChannel();

        Assert.Throws<ArgumentException>(() =>
            channel.UpdateBranding(
                url,
                null,
                _createdAt.AddMinutes(10)));
    }

    [Fact]
    public void UpdateBranding_WithSameUrls_DoesNotUpdateTimestamp()
    {
        var channel = CreateChannel();

        channel.UpdateBranding(
            "https://example.com/avatar.png",
            null,
            _createdAt.AddMinutes(10));

        var originalUpdatedAt = channel.UpdatedAtUtc;

        channel.UpdateBranding(
            "https://example.com/avatar.png",
            null,
            _createdAt.AddMinutes(20));

        Assert.Equal(originalUpdatedAt, channel.UpdatedAtUtc);
    }

    [Fact]
    public void Activate_WhenDraft_ActivatesChannel()
    {
        var channel = CreateChannel();
        var activatedAt = _createdAt.AddMinutes(10);

        channel.Activate(activatedAt);

        Assert.Equal(ChannelStatus.Active, channel.Status);
        Assert.Equal(activatedAt, channel.UpdatedAtUtc);
    }

    [Fact]
    public void Activate_WhenNotDraft_ThrowsInvalidOperationException()
    {
        var channel = CreateActiveChannel();

        Assert.Throws<InvalidOperationException>(() =>
            channel.Activate(_createdAt.AddMinutes(20)));
    }

    [Fact]
    public void Suspend_WhenActive_SuspendsChannel()
    {
        var channel = CreateActiveChannel();
        var suspendedAt = _createdAt.AddMinutes(20);

        channel.Suspend(suspendedAt);

        Assert.Equal(ChannelStatus.Suspended, channel.Status);
        Assert.Equal(suspendedAt, channel.UpdatedAtUtc);
    }

    [Fact]
    public void Suspend_WhenNotActive_ThrowsInvalidOperationException()
    {
        var channel = CreateChannel();

        Assert.Throws<InvalidOperationException>(() =>
            channel.Suspend(_createdAt.AddMinutes(10)));
    }

    [Fact]
    public void Reactivate_WhenSuspended_ReactivatesChannel()
    {
        var channel = CreateActiveChannel();
        channel.Suspend(_createdAt.AddMinutes(10));

        var reactivatedAt = _createdAt.AddMinutes(20);

        channel.Reactivate(reactivatedAt);

        Assert.Equal(ChannelStatus.Active, channel.Status);
        Assert.Equal(reactivatedAt, channel.UpdatedAtUtc);
    }

    [Fact]
    public void Reactivate_WhenNotSuspended_ThrowsInvalidOperationException()
    {
        var channel = CreateActiveChannel();

        Assert.Throws<InvalidOperationException>(() =>
            channel.Reactivate(_createdAt.AddMinutes(20)));
    }

    [Fact]
    public void Archive_WhenDraft_ArchivesChannel()
    {
        var channel = CreateChannel();
        var archivedAt = _createdAt.AddMinutes(10);

        channel.Archive(archivedAt);

        Assert.Equal(ChannelStatus.Archived, channel.Status);
        Assert.Equal(archivedAt, channel.UpdatedAtUtc);
    }

    [Fact]
    public void Archive_WhenAlreadyArchived_DoesNotUpdateTimestamp()
    {
        var channel = CreateChannel();
        channel.Archive(_createdAt.AddMinutes(10));

        var originalUpdatedAt = channel.UpdatedAtUtc;

        channel.Archive(_createdAt.AddMinutes(20));

        Assert.Equal(originalUpdatedAt, channel.UpdatedAtUtc);
    }

    [Fact]
    public void UpdateDetails_WhenArchived_ThrowsInvalidOperationException()
    {
        var channel = CreateChannel();
        channel.Archive(_createdAt.AddMinutes(10));

        Assert.Throws<InvalidOperationException>(() =>
            channel.UpdateDetails(
                "Updated Name",
                "updated-name",
                null,
                _createdAt.AddMinutes(20)));
    }

    [Fact]
    public void UpdateBranding_WhenArchived_ThrowsInvalidOperationException()
    {
        var channel = CreateChannel();
        channel.Archive(_createdAt.AddMinutes(10));

        Assert.Throws<InvalidOperationException>(() =>
            channel.UpdateBranding(
                null,
                null,
                _createdAt.AddMinutes(20)));
    }

    [Fact]
    public void Archive_WhenSuspended_ArchivesChannel()
    {
        var channel = CreateActiveChannel();
        channel.Suspend(_createdAt.AddMinutes(10));

        channel.Archive(_createdAt.AddMinutes(20));

        Assert.Equal(ChannelStatus.Archived, channel.Status);
    }

    [Fact]
    public void Reactivate_WhenArchived_ThrowsInvalidOperationException()
    {
        var channel = CreateChannel();
        channel.Archive(_createdAt.AddMinutes(10));

        Assert.Throws<InvalidOperationException>(() =>
            channel.Reactivate(_createdAt.AddMinutes(20)));
    }

    [Fact]
    public void Activate_WithEarlierTimestamp_ThrowsArgumentException()
    {
        var channel = CreateChannel();

        Assert.Throws<ArgumentException>(() =>
            channel.Activate(_createdAt.AddSeconds(-1)));
    }

    [Fact]
    public void UpdateDetails_WithEarlierTimestamp_ThrowsArgumentException()
    {
        var channel = CreateChannel();

        Assert.Throws<ArgumentException>(() =>
            channel.UpdateDetails(
                "Updated Name",
                "updated-name",
                null,
                _createdAt.AddSeconds(-1)));
    }

    private Channel CreateChannel()
    {
        return Channel.Create(
            _workspaceId,
            _createdByUserId,
            "ABC Electronics",
            "ABC-Electronics",
            "Electronics and gadgets",
            _createdAt);
    }

    private Channel CreateActiveChannel()
    {
        var channel = CreateChannel();
        channel.Activate(_createdAt.AddMinutes(1));
        return channel;
    }
}
