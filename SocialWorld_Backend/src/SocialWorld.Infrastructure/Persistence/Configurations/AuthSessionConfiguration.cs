using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialWorld.Infrastructure.Persistence.Authentication;

namespace SocialWorld.Infrastructure.Persistence.Configurations;

public sealed class AuthSessionConfiguration : IEntityTypeConfiguration<AuthSession>
{
    private static DateTime RequireUtc(DateTime value)
        => value.Kind == DateTimeKind.Utc
            ? value
            : throw new InvalidOperationException("Authentication session timestamps must be supplied as UTC.");

    public void Configure(EntityTypeBuilder<AuthSession> session)
    {
        session.HasKey(x => x.Id);
        session.Property(x => x.Id).ValueGeneratedNever();
        session.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(7)")
            .HasConversion(value => RequireUtc(value), value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
            .HasDefaultValueSql("SYSUTCDATETIME()");
        session.Property(x => x.AbsoluteExpiresAtUtc).HasColumnType("datetime2(7)")
            .HasConversion(value => RequireUtc(value), value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        session.Property(x => x.RevokedAtUtc).HasColumnType("datetime2(7)");
        session.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();

        session.HasIndex(x => new { x.UserId, x.RevokedAtUtc, x.AbsoluteExpiresAtUtc })
            .HasDatabaseName("IX_AuthSessions_UserId_Active");
        session.HasIndex(x => x.AbsoluteExpiresAtUtc)
            .HasDatabaseName("IX_AuthSessions_AbsoluteExpiresAtUtc");
        session.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        session.ToTable("AuthSessions", table =>
        {
            table.HasCheckConstraint("CK_AuthSessions_ExpiryAfterCreation",
                "[AbsoluteExpiresAtUtc] > [CreatedAtUtc]");
            table.HasCheckConstraint("CK_AuthSessions_RevokedAfterCreation",
                "[RevokedAtUtc] IS NULL OR [RevokedAtUtc] >= [CreatedAtUtc]");
        });
    }
}
