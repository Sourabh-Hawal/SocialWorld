using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialWorld.Infrastructure.Identity;

namespace SocialWorld.Infrastructure.Persistence.Configurations;

public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    private static DateTime RequireUtc(DateTime value)
        => value.Kind == DateTimeKind.Utc
            ? value
            : throw new InvalidOperationException("CreatedAtUtc must be supplied as UTC.");

    public void Configure(EntityTypeBuilder<ApplicationUser> user)
    {
        user.Property(x => x.UserName).HasMaxLength(30).IsRequired();
        user.Property(x => x.NormalizedUserName).HasMaxLength(30).IsRequired();
        user.Property(x => x.Email).HasMaxLength(256).IsRequired();
        user.Property(x => x.NormalizedEmail).HasMaxLength(256).IsRequired();
        user.Property(x => x.DisplayName).HasMaxLength(80).IsRequired();
        user.Property(x => x.PhoneNumber).HasMaxLength(256);
        user.Property(x => x.CreatedAtUtc)
            .HasColumnType("datetime2(7)")
            .HasConversion(value => RequireUtc(value), value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
            .HasDefaultValueSql("SYSUTCDATETIME()");
        user.Property(x => x.IsSuspended).HasDefaultValue(false);
        user.Property(x => x.LockoutEnabled).HasDefaultValue(true);
        user.Property(x => x.AccessFailedCount).HasDefaultValue(0);
        user.Property(x => x.EmailConfirmed).HasDefaultValue(false);
        user.Property(x => x.PhoneNumberConfirmed).HasDefaultValue(false);
        user.Property(x => x.TwoFactorEnabled).HasDefaultValue(false);

        user.HasIndex(x => x.NormalizedUserName).HasDatabaseName("UserNameIndex")
            .IsUnique().HasFilter(null);
        user.HasIndex(x => x.NormalizedEmail).HasDatabaseName("EmailIndex")
            .IsUnique().HasFilter(null);

        user.ToTable("AspNetUsers", table =>
        {
            table.HasCheckConstraint("CK_AspNetUsers_UserName",
                "LEN([UserName]) BETWEEN 3 AND 30 AND [UserName] COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[^A-Za-z0-9_]%'");
            table.HasCheckConstraint("CK_AspNetUsers_NormalizedUserName",
                "LEN([NormalizedUserName]) BETWEEN 3 AND 30 AND [NormalizedUserName] COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[^A-Z0-9_]%'");
            table.HasCheckConstraint("CK_AspNetUsers_Email", "LEN(LTRIM(RTRIM([Email]))) > 0");
            table.HasCheckConstraint("CK_AspNetUsers_NormalizedEmail", "LEN(LTRIM(RTRIM([NormalizedEmail]))) > 0");
            table.HasCheckConstraint("CK_AspNetUsers_DisplayName", "LEN(LTRIM(RTRIM([DisplayName]))) > 0");
            table.HasCheckConstraint("CK_AspNetUsers_AccessFailedCount", "[AccessFailedCount] >= 0");
        });
    }
}
