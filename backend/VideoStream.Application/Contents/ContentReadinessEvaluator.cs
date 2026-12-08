using System;
using VideoStream.Domain.Contents;

namespace VideoStream.Application.Contents;

public static class ContentReadinessEvaluator
{
    public static ContentStatus Evaluate(IEnumerable<MediaAsset> mediaAssets)
    {
        ArgumentNullException.ThrowIfNull(mediaAssets);

        var requiredAssets = mediaAssets
            .Where(asset => asset.IsRequiredForContentReadiness)
            .ToList();

         // Content cannot become Ready without required assets.
        if (requiredAssets.Count == 0)
            return ContentStatus.Processing;

        // A failed or archived required asset prevents readiness.
        if (requiredAssets.Any(asset =>
                asset.Status == MediaAssetStatus.Failed ||
                asset.Status == MediaAssetStatus.Archived))
        {
            return ContentStatus.Failed;
        }

        // Content becomes Ready only when every required
        // asset has completed successfully.
        if (requiredAssets.All(asset =>
                asset.Status == MediaAssetStatus.Ready))
        {
            return ContentStatus.Ready;
        }

        // At least one required asset is still pending.
        return ContentStatus.Processing;
    }
}
