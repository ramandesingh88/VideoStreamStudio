using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VideoStream.Domain.Contents;

namespace VideoStream.Infrastructure.Persistence.Configurations;

public sealed class MediaAssetConfiguration : IEntityTypeConfiguration<MediaAsset>
{
    public void Configure(EntityTypeBuilder<MediaAsset> builder)
    {
        builder.ToTable("media_assets");

        builder.HasKey(mediaAsset => mediaAsset.Id);

        builder.Property(mediaAsset => mediaAsset.ContentId)
            .IsRequired();

        builder.HasOne<Content>()
            .WithMany()
            .HasForeignKey(asset => asset.ContentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(mediaAsset => mediaAsset.AssetType)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(asset => asset.MediaType)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(asset => asset.StorageProvider)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(asset => asset.StorageKey)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(asset => asset.FileName)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(asset => asset.MimeType)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(asset => asset.FileSizeBytes)
            .IsRequired();

        builder.Property(asset => asset.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(asset => asset.IsRequiredForContentReadiness)
            .IsRequired();

        builder.Property(asset => asset.CreatedAtUtc)
            .IsRequired();

        builder.Property(asset => asset.UpdatedAtUtc);

        builder.HasIndex(asset => asset.ContentId);

        builder.HasIndex(asset => new
        {
            asset.ContentId,
            asset.Status
        });

        builder.HasIndex(asset => new
        {
            asset.ContentId,
            asset.IsRequiredForContentReadiness
        });

        builder.HasIndex(asset => new
        {
            asset.StorageProvider,
            asset.StorageKey
        }).IsUnique();
    }
}
