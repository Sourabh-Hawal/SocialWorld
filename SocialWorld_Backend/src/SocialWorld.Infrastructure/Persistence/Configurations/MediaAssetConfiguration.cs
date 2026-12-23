using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialWorld.Infrastructure.Persistence.Profiles;

namespace SocialWorld.Infrastructure.Persistence.Configurations;

public sealed class MediaAssetConfiguration : IEntityTypeConfiguration<MediaAsset>
{
    private static DateTime RequireUtc(DateTime value)
        => value.Kind == DateTimeKind.Utc
            ? value
            : throw new InvalidOperationException("Media timestamps must be supplied as UTC.");

    public void Configure(EntityTypeBuilder<MediaAsset> asset)
    {
        asset.HasKey(x => x.Id);
        asset.Property(x => x.Id).ValueGeneratedNever();
        asset.Property(x => x.StorageKey).HasMaxLength(260).IsRequired();
        asset.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
        asset.Property(x => x.ByteLength).IsRequired();
        asset.Property(x => x.DurationSeconds).HasColumnType("decimal(8,2)");
        asset.Property(x => x.ProcessingStatus).HasDefaultValue(MediaProcessingStatus.Staged);
        asset.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(7)")
            .HasConversion(value => RequireUtc(value), value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
            .HasDefaultValueSql("SYSUTCDATETIME()");
        asset.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();

        asset.HasIndex(x => x.StorageKey).IsUnique().HasDatabaseName("UQ_MediaAssets_StorageKey");
        asset.HasIndex(x => x.OwnerUserId).HasDatabaseName("IX_MediaAssets_OwnerUserId");
        asset.HasAlternateKey(x => new { x.Id, x.OwnerUserId }).HasName("AK_MediaAssets_Id_OwnerUserId");
        asset.HasOne(x => x.Owner).WithMany().HasForeignKey(x => x.OwnerUserId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_MediaAssets_AspNetUsers_OwnerUserId");

        asset.ToTable("MediaAssets", table =>
        {
            table.HasCheckConstraint("CK_MediaAssets_ByteLength", "[ByteLength] > 0");
            table.HasCheckConstraint("CK_MediaAssets_Width", "[Width] IS NULL OR [Width] > 0");
            table.HasCheckConstraint("CK_MediaAssets_Height", "[Height] IS NULL OR [Height] > 0");
            table.HasCheckConstraint("CK_MediaAssets_Duration", "[DurationSeconds] IS NULL OR [DurationSeconds] >= 0");
            table.HasCheckConstraint("CK_MediaAssets_Status", "[ProcessingStatus] IN (0, 1)");
            table.HasCheckConstraint("CK_MediaAssets_StorageKey", "LEN([StorageKey]) > 0");
            table.HasCheckConstraint("CK_MediaAssets_ContentType", "LEN([ContentType]) > 0");
        });
    }
}
