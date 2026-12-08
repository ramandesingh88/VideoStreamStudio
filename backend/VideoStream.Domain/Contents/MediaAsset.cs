using VideoStream.Domain.Common;

namespace VideoStream.Domain.Contents;

public sealed class MediaAsset : AuditableEntity
{
    public Guid ContentId { get; private set; }
    public MediaAssetType AssetType { get; private set; }
    public ContentType MediaType { get; private set; }
    public StorageProvider StorageProvider { get; private set; }
    public string StorageKey { get; private set; }
    public string FileName { get; private set; }
    public string MimeType { get; private set; }
    public long FileSizeBytes { get; private set; }
    public MediaAssetStatus Status { get; private set; }
    public bool IsRequiredForContentReadiness { get; private set; }

    private MediaAsset(
        Guid contentId,
        MediaAssetType assetType,
        ContentType mediaType,
        bool isRequiredForContentReadiness,
        StorageProvider storageProvider,
        string storageKey,
        string fileName,
        string mimeType,
        long fileSizeBytes,
        DateTimeOffset createdAtUtc):base(createdAtUtc)
    {
        ContentId = contentId;
        AssetType = assetType;
        MediaType = mediaType;
        IsRequiredForContentReadiness = isRequiredForContentReadiness;
        StorageProvider = storageProvider;
        StorageKey = storageKey;
        FileName = fileName;
        MimeType = mimeType;
        FileSizeBytes = fileSizeBytes;
        Status = MediaAssetStatus.Uploading;
    }

    public static MediaAsset Create(
        Guid contentId,
        MediaAssetType assetType,
        ContentType mediaType,
        bool isRequiredForContentReadiness,
        StorageProvider storageProvider,
        string storageKey,
        string fileName,
        string mimetype,
        long fileSizeBytes,
        DateTimeOffset createdAtUtc)
    {

        if(contentId == Guid.Empty)
        {
            throw new ArgumentException("Content ID cannot be empty.", nameof(contentId));
        }

        ValidateEnum(assetType, nameof(assetType));
        ValidateEnum(mediaType, nameof(mediaType));
        ValidateEnum(storageProvider, nameof(storageProvider));

        var normalizedStorageKey = ValidateStorageKey(storageKey);
        var normalizedFileName = ValidateFileName(fileName);
        var normalizedContentType = ValidateMimeType(mimetype);

        if (fileSizeBytes < 0)
            throw new ArgumentOutOfRangeException(
                nameof(fileSizeBytes),
                "File size cannot be negative.");

        ValidateAssetTypeAndMediaType(assetType, mediaType);

        return new MediaAsset(
            contentId,
            assetType,
            mediaType,
            isRequiredForContentReadiness,
            storageProvider,
            normalizedStorageKey,
            normalizedFileName,
            normalizedContentType,
            fileSizeBytes,
            createdAtUtc);
    }

    public void StartProcessing(DateTimeOffset processingStartedAtUtc)
    {
        if (Status != MediaAssetStatus.Uploading &&
            Status != MediaAssetStatus.Failed)
        {
            throw new InvalidOperationException(
                "Only uploading or failed assets can be processed.");
        }

        MarkAsUpdated(processingStartedAtUtc);
        Status = MediaAssetStatus.Processing;
    }

    public void MarkReady(DateTimeOffset completedAtUtc)
    {
        if (Status != MediaAssetStatus.Processing)
        {
            throw new InvalidOperationException(
                "Only processing assets can be marked as ready.");
        }

        MarkAsUpdated(completedAtUtc);
        Status = MediaAssetStatus.Ready;
    }

    public void MarkFailed(DateTimeOffset failedAtUtc)
    {
        if (Status != MediaAssetStatus.Processing)
        {
            throw new InvalidOperationException(
                "Only processing assets can be marked as failed.");
        }

        MarkAsUpdated(failedAtUtc);
        Status = MediaAssetStatus.Failed;
    }

    public void UpdateStorageMetadata(
        string storageKey,
        string fileName,
        string contentType,
        long fileSizeBytes,
        DateTimeOffset updatedAtUtc)
    {
        EnsureNotArchived();

        var normalizedStorageKey = ValidateStorageKey(storageKey);
        var normalizedFileName = ValidateFileName(fileName);
        var normalizedContentType = ValidateMimeType(contentType);

        if (fileSizeBytes < 0)
            throw new ArgumentOutOfRangeException(
                nameof(fileSizeBytes),
                "File size cannot be negative.");

        if (StorageKey == normalizedStorageKey &&
            FileName == normalizedFileName &&
            MimeType == normalizedContentType &&
            FileSizeBytes == fileSizeBytes)
        {
            return;
        }

        MarkAsUpdated(updatedAtUtc);

        StorageKey = normalizedStorageKey;
        FileName = normalizedFileName;
        MimeType = normalizedContentType;
        FileSizeBytes = fileSizeBytes;
    }

    public void Archive(DateTimeOffset archivedAtUtc)
    {
        if (Status == MediaAssetStatus.Archived)
            return;

        MarkAsUpdated(archivedAtUtc);
        Status = MediaAssetStatus.Archived;
    }

    private void EnsureNotArchived()
    {
        if (Status == MediaAssetStatus.Archived)
        {
            throw new InvalidOperationException(
                "Archived media assets cannot be modified.");
        }
    }



    private static void ValidateAssetTypeAndMediaType(
        MediaAssetType assetType,
        ContentType mediaType)
    {
        if (assetType == MediaAssetType.Thumbnail &&
            mediaType != ContentType.Image)
        {
            throw new ArgumentException(
                "Thumbnail assets must have Image media type.",
                nameof(mediaType));
        }

        if (assetType == MediaAssetType.AudioTrack &&
            mediaType != ContentType.Audio)
        {
            throw new ArgumentException(
                "Audio track assets must have Audio media type.",
                nameof(mediaType));
        }

        if ((assetType == MediaAssetType.Original ||
             assetType == MediaAssetType.VideoRendition ||
             assetType == MediaAssetType.Preview) &&
            mediaType != ContentType.Video)
        {
            throw new ArgumentException(
                "This asset type must have Video media type.",
                nameof(mediaType));
        }

        if (assetType == MediaAssetType.Subtitle &&
            mediaType != ContentType.Audio)
        {
            throw new ArgumentException(
                "Subtitle assets must use the Audio media type.",
                nameof(mediaType));
        }
    }

    private static string ValidateStorageKey(string storageKey)
    {
        if (string.IsNullOrWhiteSpace(storageKey))
            throw new ArgumentException(
                "Storage key is required.", nameof(storageKey));

        return storageKey.Trim();
    }

    private static string ValidateFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException(
                "File name is required.", nameof(fileName));

        return fileName.Trim();
    }

    private static string ValidateMimeType(string mimetype)
    {
        if (string.IsNullOrWhiteSpace(mimetype))
            throw new ArgumentException(
                "MIME type is required.", nameof(mimetype));

        return mimetype.Trim().ToLowerInvariant();
    }

    private static void ValidateEnum<TEnum>(
        TEnum value,
        string parameterName)
        where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new ArgumentException(
                $"Invalid {parameterName}.", parameterName);
        }
    }
}
