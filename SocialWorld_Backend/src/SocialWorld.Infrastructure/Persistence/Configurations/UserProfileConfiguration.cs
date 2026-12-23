using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialWorld.Infrastructure.Persistence.Profiles;

namespace SocialWorld.Infrastructure.Persistence.Configurations;

public sealed class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    private static DateTime RequireUtc(DateTime value)
        => value.Kind == DateTimeKind.Utc
            ? value
            : throw new InvalidOperationException("Profile timestamps must be supplied as UTC.");

    public void Configure(EntityTypeBuilder<UserProfile> profile)
    {
        profile.HasKey(x => x.UserId);
        profile.Property(x => x.UserId).ValueGeneratedNever();
        profile.Property(x => x.Bio).HasMaxLength(500);
        profile.Property(x => x.Website).HasMaxLength(2048);
        profile.Property(x => x.Location).HasMaxLength(100);
        profile.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(7)")
            .HasConversion(value => RequireUtc(value), value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
            .HasDefaultValueSql("SYSUTCDATETIME()");
        profile.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();

        profile.HasIndex(x => x.AvatarAssetId)
            .IsUnique()
            .HasFilter("[AvatarAssetId] IS NOT NULL")
            .HasDatabaseName("UQ_UserProfiles_AvatarAssetId");
        profile.HasOne(x => x.User).WithOne().HasForeignKey<UserProfile>(x => x.UserId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_UserProfiles_AspNetUsers_UserId");
        profile.HasOne(x => x.AvatarAsset).WithMany()
            .HasForeignKey(x => new { x.AvatarAssetId, x.UserId })
            .HasPrincipalKey(x => new { x.Id, x.OwnerUserId })
            .IsRequired(false)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_UserProfiles_MediaAssets_Avatar");

        profile.ToTable("UserProfiles", table =>
        {
            table.HasCheckConstraint("CK_UserProfiles_Bio", "[Bio] IS NULL OR LEN([Bio]) > 0");
            table.HasCheckConstraint("CK_UserProfiles_Website", "[Website] IS NULL OR LEN([Website]) > 0");
            table.HasCheckConstraint("CK_UserProfiles_Location", "[Location] IS NULL OR LEN([Location]) > 0");
        });
    }
}
