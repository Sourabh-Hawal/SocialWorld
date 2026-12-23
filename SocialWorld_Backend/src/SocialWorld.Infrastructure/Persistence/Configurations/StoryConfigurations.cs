using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialWorld.Infrastructure.Persistence.Stories;

namespace SocialWorld.Infrastructure.Persistence.Configurations;

public sealed class StoryConfiguration : IEntityTypeConfiguration<Story>
{
    public void Configure(EntityTypeBuilder<Story> story)
    {
        story.HasKey(x => x.Id);
        story.Property(x => x.Id).ValueGeneratedNever();
        story.Property(x => x.CreatedAtUtc).UtcColumn();
        story.Property(x => x.ExpiresAtUtc).UtcColumn();
        story.Property(x => x.DeletedAtUtc).UtcColumn();
        story.HasIndex(x => new { x.UserId, x.CreatedAtUtc, x.Id })
            .IsDescending(false, true, true)
            .HasDatabaseName("IX_Stories_UserId_CreatedAtUtc_Id");
        story.HasIndex(x => new { x.ExpiresAtUtc, x.CreatedAtUtc, x.Id })
            .IsDescending(false, true, true)
            .HasDatabaseName("IX_Stories_ExpiresAtUtc_CreatedAtUtc_Id")
            .HasFilter("[DeletedAtUtc] IS NULL");
        story.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Stories_AspNetUsers_UserId");
        story.ToTable("Stories", table =>
        {
            table.HasCheckConstraint("CK_Stories_Expiry", "[ExpiresAtUtc] > [CreatedAtUtc]");
            table.HasCheckConstraint("CK_Stories_DeleteExpiry", "[DeletedAtUtc] IS NULL OR [DeletedAtUtc] >= [CreatedAtUtc]");
        });
    }
}

public sealed class StoryMediaConfiguration : IEntityTypeConfiguration<StoryMedia>
{
    public void Configure(EntityTypeBuilder<StoryMedia> media)
    {
        media.HasKey(x => x.Id);
        media.Property(x => x.Id).ValueGeneratedNever();
        media.Property(x => x.CreatedAtUtc).UtcColumn();
        media.HasIndex(x => new { x.StoryId, x.Position }).IsUnique()
            .HasDatabaseName("UQ_StoryMedia_StoryId_Position");
        media.HasIndex(x => new { x.StoryId, x.AssetId }).IsUnique()
            .HasDatabaseName("UQ_StoryMedia_StoryId_AssetId");
        media.HasOne(x => x.Story).WithMany(x => x.Media).HasForeignKey(x => x.StoryId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_StoryMedia_Stories_StoryId");
        media.HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_StoryMedia_MediaAssets_AssetId");
        media.ToTable("StoryMedia", table => table.HasCheckConstraint("CK_StoryMedia_Position", "[Position] >= 0"));
    }
}

public sealed class StoryViewConfiguration : IEntityTypeConfiguration<StoryView>
{
    public void Configure(EntityTypeBuilder<StoryView> view)
    {
        view.HasKey(x => new { x.StoryId, x.ViewerId });
        view.Property(x => x.ViewedAtUtc).UtcColumn();
        view.HasIndex(x => new { x.ViewerId, x.ViewedAtUtc, x.StoryId })
            .IsDescending(false, true, true)
            .HasDatabaseName("IX_StoryViews_ViewerId_ViewedAtUtc_StoryId");
        view.HasOne(x => x.Story).WithMany(x => x.Views).HasForeignKey(x => x.StoryId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_StoryViews_Stories_StoryId");
        view.HasOne(x => x.Viewer).WithMany().HasForeignKey(x => x.ViewerId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_StoryViews_AspNetUsers_ViewerId");
        view.ToTable("StoryViews");
    }
}
