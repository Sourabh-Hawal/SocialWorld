using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialWorld.Infrastructure.Persistence.Authentication;

namespace SocialWorld.Infrastructure.Persistence.Configurations;

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    private static DateTime RequireUtc(DateTime value)
        => value.Kind == DateTimeKind.Utc
            ? value
            : throw new InvalidOperationException("Refresh-token timestamps must be supplied as UTC.");

    public void Configure(EntityTypeBuilder<RefreshToken> token)
    {
        token.HasKey(x => x.Id);
        token.Property(x => x.Id).ValueGeneratedNever();
        token.Property(x => x.TokenHash).HasColumnType("binary(32)").IsRequired();
        token.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(7)")
            .HasConversion(value => RequireUtc(value), value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
            .HasDefaultValueSql("SYSUTCDATETIME()");
        token.Property(x => x.ExpiresAtUtc).HasColumnType("datetime2(7)")
            .HasConversion(value => RequireUtc(value), value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
        token.Property(x => x.UsedAtUtc).HasColumnType("datetime2(7)");
        token.Property(x => x.RevokedAtUtc).HasColumnType("datetime2(7)");
        token.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();

        token.HasIndex(x => x.TokenHash).HasDatabaseName("UQ_RefreshTokens_TokenHash").IsUnique();
        token.HasIndex(x => new { x.SessionId, x.CreatedAtUtc })
            .HasDatabaseName("IX_RefreshTokens_SessionId_CreatedAtUtc");
        token.HasIndex(x => x.FamilyId).HasDatabaseName("IX_RefreshTokens_FamilyId");
        token.HasIndex(x => x.ReplacedById).HasDatabaseName("UQ_RefreshTokens_ReplacedById")
            .IsUnique().HasFilter("[ReplacedById] IS NOT NULL");

        token.HasOne(x => x.Session).WithMany(x => x.RefreshTokens).HasForeignKey(x => x.SessionId)
            .OnDelete(DeleteBehavior.NoAction);
        token.HasOne(x => x.ReplacedBy).WithMany(x => x.Replacements).HasForeignKey(x => x.ReplacedById)
            .OnDelete(DeleteBehavior.NoAction);

        token.ToTable("RefreshTokens", table =>
        {
            table.HasCheckConstraint("CK_RefreshTokens_ExpiryAfterCreation",
                "[ExpiresAtUtc] > [CreatedAtUtc]");
            table.HasCheckConstraint("CK_RefreshTokens_UsedAfterCreation",
                "[UsedAtUtc] IS NULL OR [UsedAtUtc] >= [CreatedAtUtc]");
            table.HasCheckConstraint("CK_RefreshTokens_RevokedAfterCreation",
                "[RevokedAtUtc] IS NULL OR [RevokedAtUtc] >= [CreatedAtUtc]");
            table.HasCheckConstraint("CK_RefreshTokens_NotSelfReplacement",
                "[ReplacedById] IS NULL OR [ReplacedById] <> [Id]");
        });
    }
}
