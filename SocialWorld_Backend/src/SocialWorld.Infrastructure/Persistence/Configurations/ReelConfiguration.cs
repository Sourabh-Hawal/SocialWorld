using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialWorld.Infrastructure.Persistence.Reels;

namespace SocialWorld.Infrastructure.Persistence.Configurations;

public sealed class ReelViewConfiguration : IEntityTypeConfiguration<ReelView>
{
    public void Configure(EntityTypeBuilder<ReelView> view)
    {
        view.HasKey(item => new { item.PostId, item.ViewerId });
        view.Property(item => item.ViewedAtUtc).UtcColumn();
        view.HasIndex(item => new { item.PostId, item.ViewedAtUtc, item.ViewerId })
            .HasDatabaseName("IX_ReelViews_PostId_ViewedAtUtc");
        view.HasOne(item => item.Post).WithMany().HasForeignKey(item => item.PostId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ReelViews_Posts_PostId");
        view.HasOne(item => item.Viewer).WithMany().HasForeignKey(item => item.ViewerId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ReelViews_AspNetUsers_ViewerId");
        view.ToTable("ReelViews");
    }
}
