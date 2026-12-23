using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialWorld.Infrastructure.Persistence.Follows;

namespace SocialWorld.Infrastructure.Persistence.Configurations;

internal static class FollowTimestamps
{
    public static DateTime RequireUtc(DateTime value)
        => value.Kind == DateTimeKind.Utc
            ? value
            : throw new InvalidOperationException("Follow timestamps must be supplied as UTC.");

    public static PropertyBuilder<DateTime> UtcColumn(this PropertyBuilder<DateTime> property)
        => property.HasColumnType("datetime2(7)")
            .HasConversion(value => RequireUtc(value), value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
            .HasDefaultValueSql("SYSUTCDATETIME()");

    public static PropertyBuilder<DateTime?> UtcColumn(this PropertyBuilder<DateTime?> property)
        => property.HasColumnType("datetime2(7)")
            .HasConversion(
                value => value.HasValue ? RequireUtc(value.Value) : value,
                value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : value);
}

public sealed class UserFollowConfiguration : IEntityTypeConfiguration<UserFollow>
{
    public void Configure(EntityTypeBuilder<UserFollow> follow)
    {
        follow.HasKey(x => new { x.FollowerId, x.FollowedId }).HasName("PK_UserFollows");
        follow.Property(x => x.CreatedAtUtc).UtcColumn();

        // Follower list of one account, newest first, with a stable tie-breaker.
        follow.HasIndex(x => new { x.FollowedId, x.CreatedAtUtc, x.FollowerId })
            .HasDatabaseName("IX_UserFollows_FollowedId_CreatedAtUtc");
        // Following list of one account, newest first. The primary key alone cannot order by time.
        follow.HasIndex(x => new { x.FollowerId, x.CreatedAtUtc, x.FollowedId })
            .HasDatabaseName("IX_UserFollows_FollowerId_CreatedAtUtc");

        follow.HasOne(x => x.Follower).WithMany().HasForeignKey(x => x.FollowerId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_UserFollows_AspNetUsers_FollowerId");
        follow.HasOne(x => x.Followed).WithMany().HasForeignKey(x => x.FollowedId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_UserFollows_AspNetUsers_FollowedId");

        follow.ToTable("UserFollows", table =>
            table.HasCheckConstraint("CK_UserFollows_NotSelf", "[FollowerId] <> [FollowedId]"));
    }
}

public sealed class FollowRequestConfiguration : IEntityTypeConfiguration<FollowRequest>
{
    public void Configure(EntityTypeBuilder<FollowRequest> request)
    {
        request.HasKey(x => x.Id);
        request.Property(x => x.Id).ValueGeneratedNever();
        request.Property(x => x.CreatedAtUtc).UtcColumn();

        request.HasIndex(x => new { x.RequesterId, x.TargetId })
            .IsUnique()
            .HasDatabaseName("UQ_FollowRequests_RequesterId_TargetId");
        // Incoming requests for one account, newest first.
        request.HasIndex(x => new { x.TargetId, x.CreatedAtUtc, x.Id })
            .HasDatabaseName("IX_FollowRequests_TargetId_CreatedAtUtc");

        request.HasOne(x => x.Requester).WithMany().HasForeignKey(x => x.RequesterId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_FollowRequests_AspNetUsers_RequesterId");
        request.HasOne(x => x.Target).WithMany().HasForeignKey(x => x.TargetId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_FollowRequests_AspNetUsers_TargetId");

        request.ToTable("FollowRequests", table =>
            table.HasCheckConstraint("CK_FollowRequests_NotSelf", "[RequesterId] <> [TargetId]"));
    }
}

public sealed class UserSettingsConfiguration : IEntityTypeConfiguration<UserSettings>
{
    public void Configure(EntityTypeBuilder<UserSettings> settings)
    {
        settings.HasKey(x => x.UserId);
        settings.Property(x => x.UserId).ValueGeneratedNever();
        settings.Property(x => x.IsPrivate).HasDefaultValue(false);
        settings.Property(x => x.Theme).HasMaxLength(10).IsUnicode().HasDefaultValue(UserSettings.SystemTheme);
        settings.Property(x => x.UpdatedAtUtc).UtcColumn();
        settings.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
        settings.HasOne(x => x.User).WithOne().HasForeignKey<UserSettings>(x => x.UserId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_UserSettings_AspNetUsers_UserId");
        settings.ToTable("UserSettings", table =>
            table.HasCheckConstraint("CK_UserSettings_Theme", "[Theme] IN (N'system', N'light', N'dark')"));
    }
}
