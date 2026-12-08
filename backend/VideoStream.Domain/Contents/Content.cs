using VideoStream.Domain.Common;

namespace VideoStream.Domain.Contents;

public sealed class Content : AuditableEntity
{
    public Guid WorkspaceId { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    public string Title { get; private set; }

    public string? Description { get; private set; }

    public ContentSource Source { get; private set; }

    public ContentType Type { get; private set; }

    public ContentStatus Status { get; private set; }

    private Content(
        Guid workspaceId,
        Guid createdByUserId,
        string title,
        string? description,
        ContentSource source,
        ContentType type,
        DateTimeOffset createdAtUtc)
        : base(createdAtUtc)
    {
        WorkspaceId = workspaceId;
        CreatedByUserId = createdByUserId;
        Title = title;
        Description = description;
        Source = source;
        Type = type;
        Status = ContentStatus.Draft;
    }

    public static Content Create(
        Guid workspaceId,
        Guid createdByUserId,
        string title,
        string? description,
        ContentSource source,
        ContentType type,
        DateTimeOffset createdAtUtc)
    {
        ValidateIdentifiers(workspaceId, createdByUserId);

        var normalizedTitle = ValidateTitle(title);
        var normalizedDescription = ValidateDescription(description);

        ValidateSource(source);
        ValidateType(type);
        ValidateSourceAndType(source, type);

        return new Content(
            workspaceId,
            createdByUserId,
            normalizedTitle,
            normalizedDescription,
            source,
            type,
            createdAtUtc);
    }

    public void UpdateDetails(
        string title,
        string? description,
        DateTimeOffset updatedAtUtc)
    {
        EnsureNotArchived();

        var normalizedTitle = ValidateTitle(title);
        var normalizedDescription = ValidateDescription(description);

        if (Title == normalizedTitle &&
            Description == normalizedDescription)
        {
            return;
        }

        MarkAsUpdated(updatedAtUtc);

        Title = normalizedTitle;
        Description = normalizedDescription;
    }

    public void StartProcessing(DateTimeOffset processingStartedAtUtc)
    {
        if (Status != ContentStatus.Draft &&
            Status != ContentStatus.Failed)
        {
            throw new InvalidOperationException(
                "Only draft or failed content can be processed.");
        }

        MarkAsUpdated(processingStartedAtUtc);
        Status = ContentStatus.Processing;
    }

    public void MarkReady(DateTimeOffset completedAtUtc)
    {
        if (Status != ContentStatus.Processing)
        {
            throw new InvalidOperationException(
                "Only processing content can be marked as ready.");
        }

        MarkAsUpdated(completedAtUtc);
        Status = ContentStatus.Ready;
    }

    public void MarkFailed(DateTimeOffset failedAtUtc)
    {
        if (Status != ContentStatus.Processing)
        {
            throw new InvalidOperationException(
                "Only processing content can be marked as failed.");
        }

        MarkAsUpdated(failedAtUtc);
        Status = ContentStatus.Failed;
    }

    public void Archive(DateTimeOffset archivedAtUtc)
    {
        if (Status == ContentStatus.Archived)
        {
            return;
        }

        MarkAsUpdated(archivedAtUtc);
        Status = ContentStatus.Archived;
    }

    private void EnsureNotArchived()
    {
        if (Status == ContentStatus.Archived)
        {
            throw new InvalidOperationException(
                "Archived content cannot be modified.");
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

    private static string ValidateTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException(
                "Content title is required.",
                nameof(title));
        }

        var normalizedTitle = title.Trim();

        if (normalizedTitle.Length < 2 ||
            normalizedTitle.Length > 200)
        {
            throw new ArgumentException(
                "Content title must be between 2 and 200 characters.",
                nameof(title));
        }

        return normalizedTitle;
    }

    private static string? ValidateDescription(string? description)
    {
        if (description is null)
        {
            return null;
        }

        var normalizedDescription = description.Trim();

        if (normalizedDescription.Length > 2000)
        {
            throw new ArgumentException(
                "Content description cannot exceed 2000 characters.",
                nameof(description));
        }

        return normalizedDescription;
    }

    private static void ValidateSource(ContentSource source)
    {
        if (!Enum.IsDefined(typeof(ContentSource), source))
        {
            throw new ArgumentException(
                "Invalid content source.",
                nameof(source));
        }
    }

    private static void ValidateType(ContentType type)
    {
        if (!Enum.IsDefined(typeof(ContentType), type))
        {
            throw new ArgumentException(
                "Invalid content type.",
                nameof(type));
        }
    }

    private static void ValidateSourceAndType(
        ContentSource source,
        ContentType type)
    {
        if (source == ContentSource.LiveStreamRecording &&
            type != ContentType.Video)
        {
            throw new ArgumentException(
                "Livestream recordings must have Video content type.",
                nameof(type));
        }
    }
}
