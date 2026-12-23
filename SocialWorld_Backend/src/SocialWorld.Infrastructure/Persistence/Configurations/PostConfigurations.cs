using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialWorld.Infrastructure.Persistence.Posts;

namespace SocialWorld.Infrastructure.Persistence.Configurations;

public sealed class PostConfiguration : IEntityTypeConfiguration<Post>
{
    public void Configure(EntityTypeBuilder<Post> post)
    {
        post.HasKey(x => x.Id);
        post.Property(x => x.Id).ValueGeneratedNever();
        post.Property(x => x.Kind).HasDefaultValue(PostKind.Image);
        post.Property(x => x.Caption).HasMaxLength(2200);
        post.Property(x => x.Location).HasMaxLength(100);
        post.Property(x => x.CreatedAtUtc).UtcColumn();
        post.Property(x => x.UpdatedAtUtc).UtcColumn();
        post.Property(x => x.ArchivedAtUtc).UtcColumn();
        post.Property(x => x.DeletedAtUtc).UtcColumn();
        post.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();

        post.HasIndex(x => new { x.UserId, x.CreatedAtUtc, x.Id })
            .IsDescending(false, true, true)
            .HasDatabaseName("IX_Posts_UserId_CreatedAtUtc");
        post.HasIndex(x => new { x.CreatedAtUtc, x.Id })
            .IsDescending(true, true)
            .HasDatabaseName("IX_Posts_Discovery_CreatedAtUtc_Id")
            .HasFilter("[DeletedAtUtc] IS NULL AND [ArchivedAtUtc] IS NULL");
        post.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Posts_AspNetUsers_UserId");

        post.ToTable("Posts", table =>
        {
            table.HasCheckConstraint("CK_Posts_Kind", "[Kind] IN (0, 1)");
            table.HasCheckConstraint("CK_Posts_Caption", "[Caption] IS NULL OR LEN([Caption]) > 0");
            table.HasCheckConstraint("CK_Posts_Location", "[Location] IS NULL OR LEN([Location]) > 0");
            table.HasCheckConstraint(
                "CK_Posts_ArchiveDelete",
                "[DeletedAtUtc] IS NULL OR [ArchivedAtUtc] IS NULL OR [ArchivedAtUtc] <= [DeletedAtUtc]");
        });
    }
}

public sealed class PostMediaConfiguration : IEntityTypeConfiguration<PostMedia>
{
    public void Configure(EntityTypeBuilder<PostMedia> media)
    {
        media.HasKey(x => x.Id);
        media.Property(x => x.Id).ValueGeneratedNever();
        media.Property(x => x.AltText).HasMaxLength(500);
        media.Property(x => x.CreatedAtUtc).UtcColumn();

        media.HasIndex(x => new { x.PostId, x.Position }).IsUnique().HasDatabaseName("UQ_PostMedia_PostId_Position");
        media.HasIndex(x => new { x.PostId, x.AssetId }).IsUnique().HasDatabaseName("UQ_PostMedia_PostId_AssetId");
        media.HasOne(x => x.Post).WithMany(x => x.Media).HasForeignKey(x => x.PostId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_PostMedia_Posts_PostId");
        media.HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_PostMedia_MediaAssets_AssetId");

        media.ToTable("PostMedia", table =>
        {
            table.HasCheckConstraint("CK_PostMedia_Position", "[Position] >= 0");
            table.HasCheckConstraint("CK_PostMedia_AltText", "[AltText] IS NULL OR LEN([AltText]) > 0");
        });
    }
}

public sealed class HashtagConfiguration : IEntityTypeConfiguration<Hashtag>
{
    public void Configure(EntityTypeBuilder<Hashtag> hashtag)
    {
        hashtag.HasKey(x => x.Id);
        hashtag.Property(x => x.Id).ValueGeneratedNever();
        hashtag.Property(x => x.Name).HasMaxLength(100).IsRequired();
        hashtag.Property(x => x.NormalizedName).HasMaxLength(100).UseCollation("Latin1_General_100_BIN2").IsRequired();
        hashtag.Property(x => x.CreatedAtUtc).UtcColumn();
        hashtag.HasIndex(x => x.NormalizedName).IsUnique().HasDatabaseName("UQ_Hashtags_NormalizedName");

        hashtag.ToTable("Hashtags", table =>
        {
            table.HasCheckConstraint("CK_Hashtags_Name", "LEN([Name]) > 0");
            table.HasCheckConstraint("CK_Hashtags_NormalizedName", "LEN([NormalizedName]) > 0");
        });
    }
}

public sealed class PostHashtagConfiguration : IEntityTypeConfiguration<PostHashtag>
{
    public void Configure(EntityTypeBuilder<PostHashtag> link)
    {
        link.HasKey(x => new { x.PostId, x.HashtagId });
        link.HasIndex(x => new { x.HashtagId, x.PostId }).HasDatabaseName("IX_PostHashtags_HashtagId_PostId");
        link.HasOne(x => x.Post).WithMany(x => x.Hashtags).HasForeignKey(x => x.PostId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_PostHashtags_Posts_PostId");
        link.HasOne(x => x.Hashtag).WithMany(x => x.Posts).HasForeignKey(x => x.HashtagId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_PostHashtags_Hashtags_HashtagId");
        link.ToTable("PostHashtags");
    }
}

public sealed class PostUserTagConfiguration : IEntityTypeConfiguration<PostUserTag>
{
    public void Configure(EntityTypeBuilder<PostUserTag> tag)
    {
        tag.HasKey(x => new { x.PostId, x.TaggedUserId });
        tag.Property(x => x.CreatedAtUtc).UtcColumn();
        tag.HasOne(x => x.Post).WithMany(x => x.UserTags).HasForeignKey(x => x.PostId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_PostUserTags_Posts_PostId");
        tag.HasOne(x => x.TaggedUser).WithMany().HasForeignKey(x => x.TaggedUserId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_PostUserTags_AspNetUsers_TaggedUserId");
        tag.ToTable("PostUserTags");
    }
}
