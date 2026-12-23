using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SocialWorld.Infrastructure.Identity;
using SocialWorld.Infrastructure.Persistence.Authentication;
using SocialWorld.Infrastructure.Persistence.Configurations;
using SocialWorld.Infrastructure.Persistence.Follows;
using SocialWorld.Infrastructure.Persistence.Engagement;
using SocialWorld.Infrastructure.Persistence.Notifications;
using SocialWorld.Infrastructure.Persistence.Posts;
using SocialWorld.Infrastructure.Persistence.Privacy;
using SocialWorld.Infrastructure.Persistence.Profiles;
using SocialWorld.Infrastructure.Persistence.Messaging;
using SocialWorld.Infrastructure.Persistence.Stories;
using SocialWorld.Infrastructure.Persistence.Reels;
using SocialWorld.Infrastructure.Persistence.Moderation;

namespace SocialWorld.Infrastructure.Persistence;

/// <summary>Identity schema V1 baseline with explicit key lengths; no passkey opt-in.</summary>
public sealed class SocialWorldDbContext(DbContextOptions<SocialWorldDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<AuthSession> AuthSessions => Set<AuthSession>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<MediaAsset> MediaAssets => Set<MediaAsset>();
    public DbSet<UserFollow> UserFollows => Set<UserFollow>();
    public DbSet<FollowRequest> FollowRequests => Set<FollowRequest>();
    public DbSet<UserSettings> UserSettings => Set<UserSettings>();
    public DbSet<UserBlock> UserBlocks => Set<UserBlock>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<PostMedia> PostMedia => Set<PostMedia>();
    public DbSet<Hashtag> Hashtags => Set<Hashtag>();
    public DbSet<PostHashtag> PostHashtags => Set<PostHashtag>();
    public DbSet<PostUserTag> PostUserTags => Set<PostUserTag>();
    public DbSet<PostLike> PostLikes => Set<PostLike>();
    public DbSet<SavedPost> SavedPosts => Set<SavedPost>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<CommentLike> CommentLikes => Set<CommentLike>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ConversationMember> ConversationMembers => Set<ConversationMember>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<MessageReadReceipt> MessageReadReceipts => Set<MessageReadReceipt>();
    public DbSet<Story> Stories => Set<Story>();
    public DbSet<StoryMedia> StoryMedia => Set<StoryMedia>();
    public DbSet<StoryView> StoryViews => Set<StoryView>();
    public DbSet<ReelView> ReelViews => Set<ReelView>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<ModerationAction> ModerationActions => Set<ModerationAction>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        if (builder.Model.FindEntityType(typeof(IdentityUserPasskey<Guid>)) is not null)
            throw new InvalidOperationException("Identity schema V3/passkeys requires a separately reviewed migration.");

        builder.UseNamedDefaultConstraints();
        builder.ApplyConfiguration(new ApplicationUserConfiguration());
        builder.ApplyConfiguration(new IdentityRoleConfiguration());
        builder.ApplyConfiguration(new AuthSessionConfiguration());
        builder.ApplyConfiguration(new RefreshTokenConfiguration());
        builder.ApplyConfiguration(new MediaAssetConfiguration());
        builder.ApplyConfiguration(new UserProfileConfiguration());
        builder.ApplyConfiguration(new UserFollowConfiguration());
        builder.ApplyConfiguration(new FollowRequestConfiguration());
        builder.ApplyConfiguration(new UserSettingsConfiguration());
        builder.ApplyConfiguration(new UserBlockConfiguration());
        builder.ApplyConfiguration(new PostConfiguration());
        builder.ApplyConfiguration(new PostMediaConfiguration());
        builder.ApplyConfiguration(new HashtagConfiguration());
        builder.ApplyConfiguration(new PostHashtagConfiguration());
        builder.ApplyConfiguration(new PostUserTagConfiguration());
        builder.ApplyConfiguration(new PostLikeConfiguration());
        builder.ApplyConfiguration(new SavedPostConfiguration());
        builder.ApplyConfiguration(new CommentConfiguration());
        builder.ApplyConfiguration(new CommentLikeConfiguration());
        builder.ApplyConfiguration(new NotificationConfiguration());
        builder.ApplyConfiguration(new ConversationConfiguration());
        builder.ApplyConfiguration(new ConversationMemberConfiguration());
        builder.ApplyConfiguration(new MessageConfiguration());
        builder.ApplyConfiguration(new MessageReadReceiptConfiguration());
        builder.ApplyConfiguration(new StoryConfiguration());
        builder.ApplyConfiguration(new StoryMediaConfiguration());
        builder.ApplyConfiguration(new StoryViewConfiguration());
        builder.ApplyConfiguration(new ReelViewConfiguration());
        builder.ApplyConfiguration(new ReportConfiguration());
        builder.ApplyConfiguration(new ModerationActionConfiguration());
        builder.ApplyConfiguration(new AuditLogConfiguration());
        builder.Entity<IdentityUserLogin<Guid>>(login =>
        {
            login.Property(x => x.LoginProvider).HasMaxLength(128);
            login.Property(x => x.ProviderKey).HasMaxLength(128);
        });
        builder.Entity<IdentityUserToken<Guid>>(token =>
        {
            token.Property(x => x.LoginProvider).HasMaxLength(128);
            token.Property(x => x.Name).HasMaxLength(128);
        });
        foreach (var foreignKey in builder.Model.GetEntityTypes().SelectMany(x => x.GetForeignKeys()))
            foreignKey.DeleteBehavior = DeleteBehavior.NoAction;
    }
}
