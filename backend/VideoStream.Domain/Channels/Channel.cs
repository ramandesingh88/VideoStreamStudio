using System;
using VideoStream.Domain.Common;

namespace VideoStream.Domain.Channels;

public class Channel : AuditableEntity
{
    public Guid WorkspaceId { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    public string Name { get; private set; }

    public string Handle { get; private set; }

    public string? Description { get; private set; }

    public string? AvatarUrl { get; private set; }

    public string? BannerUrl { get; private set; }

    public ChannelStatus Status { get; private set; }

    private Channel(Guid workspaceId, Guid createdByUserId, string name, string handle, string? description, DateTimeOffset createdAtUtc)
     : base(createdAtUtc)
    {
        WorkspaceId = workspaceId;
        CreatedByUserId = createdByUserId;
        Name = name;
        Handle = handle;
        Description = description;
        Status = ChannelStatus.Draft;
    }

    public static Channel Create(Guid workspaceId,
        Guid createdByUserId,
        string name,
        string handle,
        string? description,
        DateTimeOffset createdAtUtc)
    {
        ValidateIdentifiers(workspaceId, createdByUserId);

        var normalizedName = ValidateName(name);
        var normalizedHandle = NormalizeAndValidateHandle(handle);
        var normalizedDescription = ValidateDescription(description);

        return new Channel(
            workspaceId,
            createdByUserId,
            normalizedName,
            normalizedHandle,
            normalizedDescription,
            createdAtUtc);
    }

    public void UpdateDetails(
        string name,
        string handle,
        string? description,
        DateTimeOffset updatedAtUtc)
    {
        EnsureNotArchived();

        var normalizedName = ValidateName(name);
        var normalizedHandle = NormalizeAndValidateHandle(handle);
        var normalizedDescription = ValidateDescription(description);

        if (Name == normalizedName &&
            Handle == normalizedHandle &&
            Description == normalizedDescription)
        {
            return;
        }

        MarkAsUpdated(updatedAtUtc);

        Name = normalizedName;
        Handle = normalizedHandle;
        Description = normalizedDescription;
    }

    public void UpdateBranding(
        string? avatarUrl,
        string? bannerUrl,
        DateTimeOffset updatedAtUtc)
    {
        EnsureNotArchived();

        var normalizedAvatarUrl = ValidateOptionalUrl(avatarUrl, nameof(avatarUrl));
        var normalizedBannerUrl = ValidateOptionalUrl(bannerUrl, nameof(bannerUrl));

        if (AvatarUrl == normalizedAvatarUrl &&
            BannerUrl == normalizedBannerUrl)
        {
            return;
        }

        MarkAsUpdated(updatedAtUtc);

        AvatarUrl = normalizedAvatarUrl;
        BannerUrl = normalizedBannerUrl;
    }

    public void Activate(DateTimeOffset activatedAtUtc)
    {
        if (Status != ChannelStatus.Draft)
        {
            throw new InvalidOperationException(
                "Only draft channels can be activated.");
        }

        MarkAsUpdated(activatedAtUtc);
        Status = ChannelStatus.Active;
    }

    public void Suspend(DateTimeOffset suspendedAtUtc)
    {
        if (Status != ChannelStatus.Active)
        {
            throw new InvalidOperationException(
                "Only active channels can be suspended.");
        }

        MarkAsUpdated(suspendedAtUtc);
        Status = ChannelStatus.Suspended;
    }

    public void Reactivate(DateTimeOffset reactivatedAtUtc)
    {
        if (Status != ChannelStatus.Suspended)
        {
            throw new InvalidOperationException(
                "Only suspended channels can be reactivated.");
        }

        MarkAsUpdated(reactivatedAtUtc);
        Status = ChannelStatus.Active;
    }

    public void Archive(DateTimeOffset archivedAtUtc)
    {
        if (Status == ChannelStatus.Archived)
        {
            return;
        }

        MarkAsUpdated(archivedAtUtc);
        Status = ChannelStatus.Archived;
    }

    private void EnsureNotArchived()
    {
        if (Status == ChannelStatus.Archived)
        {
            throw new InvalidOperationException(
                "Archived channels cannot be modified.");
        }
    }

    private static void ValidateIdentifiers(
        Guid workspaceId,
        Guid createdByUserId)
    {
        if (workspaceId == Guid.Empty)
        {
            throw new ArgumentException(
                "Workspace ID cannot be empty.",
                nameof(workspaceId));
        }

        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException(
                "Creator user ID cannot be empty.",
                nameof(createdByUserId));
        }
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "Channel name is required.",
                nameof(name));
        }

        var normalizedName = name.Trim();

        if (normalizedName.Length < 2 || normalizedName.Length > 100)
        {
            throw new ArgumentException(
                "Channel name must be between 2 and 100 characters.",
                nameof(name));
        }

        return normalizedName;
    }

    private static string NormalizeAndValidateHandle(string handle)
    {
        if (string.IsNullOrWhiteSpace(handle))
        {
            throw new ArgumentException(
                "Channel handle is required.",
                nameof(handle));
        }

        var normalizedHandle = handle.Trim().ToLowerInvariant();

        if (normalizedHandle.Length < 3 || normalizedHandle.Length > 50)
        {
            throw new ArgumentException(
                "Channel handle must be between 3 and 50 characters.",
                nameof(handle));
        }

        if (normalizedHandle[0] == '-' ||
            normalizedHandle[^1] == '-')
        {
            throw new ArgumentException(
                "Channel handle cannot start or end with a hyphen.",
                nameof(handle));
        }

        if (normalizedHandle.Contains("--"))
        {
            throw new ArgumentException(
                "Channel handle cannot contain consecutive hyphens.",
                nameof(handle));
        }

        foreach (var character in normalizedHandle)
        {
            if (!char.IsAsciiLetterLower(character) &&
                !char.IsAsciiDigit(character) &&
                character != '-')
            {
                throw new ArgumentException(
                    "Channel handle can contain only lowercase letters, numbers and hyphens.",
                    nameof(handle));
            }
        }

        return normalizedHandle;
    }

    private static string? ValidateDescription(string? description)
    {
        if (description is null)
        {
            return null;
        }

        var normalizedDescription = description.Trim();

        if (normalizedDescription.Length > 1000)
        {
            throw new ArgumentException(
                "Channel description cannot exceed 1000 characters.",
                nameof(description));
        }

        return normalizedDescription.Length == 0
            ? null
            : normalizedDescription;
    }

    private static string? ValidateOptionalUrl(
        string? url,
        string parameterName)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        var normalizedUrl = url.Trim();

        if (!Uri.TryCreate(normalizedUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp &&
             uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException(
                "A valid HTTP or HTTPS URL is required.",
                parameterName);
        }

        return normalizedUrl;
    }
}
