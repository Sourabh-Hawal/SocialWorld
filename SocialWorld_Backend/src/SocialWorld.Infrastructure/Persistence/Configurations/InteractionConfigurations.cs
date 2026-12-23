using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialWorld.Infrastructure.Persistence.Engagement;

namespace SocialWorld.Infrastructure.Persistence.Configurations;

public sealed class PostLikeConfiguration : IEntityTypeConfiguration<PostLike>
{
    public void Configure(EntityTypeBuilder<PostLike> like)
    {
        like.ToTable("PostLikes");
        like.HasKey(x => new { x.PostId, x.UserId });
        like.Property(x => x.CreatedAtUtc).UtcColumn();
        like.HasIndex(x => new { x.PostId, x.CreatedAtUtc, x.UserId }).IsDescending(false, true, true);
        like.HasOne(x => x.Post).WithMany().HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.NoAction);
        like.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
    }
}

public sealed class SavedPostConfiguration : IEntityTypeConfiguration<SavedPost>
{
    public void Configure(EntityTypeBuilder<SavedPost> saved)
    {
        saved.ToTable("SavedPosts");
        saved.HasKey(x => new { x.UserId, x.PostId });
        saved.Property(x => x.CreatedAtUtc).UtcColumn();
        saved.HasIndex(x => new { x.UserId, x.CreatedAtUtc, x.PostId }).IsDescending(false, true, true);
        saved.HasOne(x => x.Post).WithMany().HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.NoAction);
        saved.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
    }
}

public sealed class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> comment)
    {
        comment.HasKey(x => x.Id);
        comment.Property(x => x.Id).ValueGeneratedNever();
        comment.HasAlternateKey(x => new { x.Id, x.PostId });
        comment.Property(x => x.Body).HasMaxLength(2000).IsRequired();
        comment.Property(x => x.CreatedAtUtc).UtcColumn();
        comment.Property(x => x.UpdatedAtUtc).UtcColumn();
        comment.Property(x => x.DeletedAtUtc).UtcColumn();
        comment.Property(x => x.RowVersion).IsRowVersion();
        comment.HasIndex(x => new { x.PostId, x.CreatedAtUtc, x.Id });
        comment.HasOne(x => x.Post).WithMany().HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.NoAction);
        comment.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        comment.HasOne(x => x.Parent).WithMany().HasForeignKey(x => new { x.ParentCommentId, x.PostId })
            .HasPrincipalKey(x => new { x.Id, x.PostId }).OnDelete(DeleteBehavior.NoAction);
        comment.ToTable("Comments", table =>
        {
            table.HasCheckConstraint("CK_Comments_Body", "[DeletedAtUtc] IS NOT NULL OR LEN(LTRIM(RTRIM([Body]))) > 0");
            table.HasCheckConstraint("CK_Comments_NotSelfParent", "[ParentCommentId] IS NULL OR [ParentCommentId] <> [Id]");
        });
    }
}

public sealed class CommentLikeConfiguration : IEntityTypeConfiguration<CommentLike>
{
    public void Configure(EntityTypeBuilder<CommentLike> like)
    {
        like.ToTable("CommentLikes");
        like.HasKey(x => new { x.CommentId, x.UserId });
        like.Property(x => x.CreatedAtUtc).UtcColumn();
        like.HasOne(x => x.Comment).WithMany().HasForeignKey(x => x.CommentId).OnDelete(DeleteBehavior.NoAction);
        like.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
    }
}
