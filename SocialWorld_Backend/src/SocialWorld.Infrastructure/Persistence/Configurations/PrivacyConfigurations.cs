using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialWorld.Infrastructure.Persistence.Privacy;

namespace SocialWorld.Infrastructure.Persistence.Configurations;

public sealed class UserBlockConfiguration : IEntityTypeConfiguration<UserBlock>
{
    public void Configure(EntityTypeBuilder<UserBlock> block)
    {
        block.HasKey(x => new { x.BlockerId, x.BlockedId }).HasName("PK_UserBlocks");
        block.Property(x => x.CreatedAtUtc).UtcColumn();

        // The caller's block list, newest first.
        block.HasIndex(x => new { x.BlockerId, x.CreatedAtUtc, x.BlockedId })
            .HasDatabaseName("IX_UserBlocks_BlockerId_CreatedAtUtc");
        // Access checks look up both directions; this serves "who blocked me".
        block.HasIndex(x => new { x.BlockedId, x.BlockerId })
            .HasDatabaseName("IX_UserBlocks_BlockedId_BlockerId");

        block.HasOne(x => x.Blocker).WithMany().HasForeignKey(x => x.BlockerId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_UserBlocks_AspNetUsers_BlockerId");
        block.HasOne(x => x.Blocked).WithMany().HasForeignKey(x => x.BlockedId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_UserBlocks_AspNetUsers_BlockedId");

        block.ToTable("UserBlocks", table =>
            table.HasCheckConstraint("CK_UserBlocks_NotSelf", "[BlockerId] <> [BlockedId]"));
    }
}
