# Database ER diagrams

Schema definition, 2 December 2026: the first diagram covers thirteen migrations through `20261201114143_ReportingModeration`, with 36 application tables plus history and 61 NO ACTION foreign keys. Phase 18 adds Reports, ModerationActions and AuditLogs with typed target integrity and auditable moderation decisions. Installation and verification outcomes are in the [execution report](26-TEST-EXECUTION-REPORT.md). Comment replies use the composite (ParentCommentId, PostId) foreign key to (Id, PostId); body/version/delete details are in the dictionary. The extended diagram below repeats the current schema and labels only deferred additions as future scope.

## Schema through Phase 18

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : memberships
    AspNetRoles ||--o{ AspNetUserRoles : grants
    AspNetUsers ||--o{ AspNetUserClaims : claims
    AspNetRoles ||--o{ AspNetRoleClaims : claims
    AspNetUsers ||--o{ AspNetUserLogins : logins
    AspNetUsers ||--o{ AspNetUserTokens : tokens
    AspNetUsers ||--o{ AuthSessions : sessions
    AuthSessions ||--o{ RefreshTokens : refreshes
    RefreshTokens o|--o| RefreshTokens : replacement
    AspNetUsers ||--o| UserProfiles : profile
    AspNetUsers ||--o{ MediaAssets : owns
    MediaAssets o|--o| UserProfiles : avatar
    AspNetUsers ||--o{ UserFollows : follower
    AspNetUsers ||--o{ UserFollows : followed
    AspNetUsers ||--o{ FollowRequests : requester
    AspNetUsers ||--o{ FollowRequests : target
    AspNetUsers ||--o| UserSettings : settings
    AspNetUsers ||--o{ UserBlocks : blocker
    AspNetUsers ||--o{ UserBlocks : blocked
    AspNetUsers ||--o{ Posts : creates
    Posts ||--o{ PostMedia : orders
    MediaAssets ||--o{ PostMedia : stores
    Posts ||--o{ PostHashtags : categorizes
    Hashtags ||--o{ PostHashtags : associates
    Posts ||--o{ PostUserTags : tags
    AspNetUsers ||--o{ PostUserTags : tagged
    Posts ||--o{ PostLikes : liked
    AspNetUsers ||--o{ PostLikes : likes
    Posts ||--o{ SavedPosts : collected
    AspNetUsers ||--o{ SavedPosts : saves
    Posts ||--o{ Comments : discussed
    AspNetUsers ||--o{ Comments : comments
    Comments o|--o{ Comments : same_post_reply
    Comments ||--o{ CommentLikes : reactions
    AspNetUsers ||--o{ CommentLikes : reacts
    AspNetUsers ||--o{ Notifications : recipient
    AspNetUsers o|--o{ Notifications : actor
    Posts o|--o{ Notifications : post_event
    Comments o|--o{ Notifications : comment_event
    Messages o|--o{ Notifications : message_event
    Conversations ||--o{ ConversationMembers : members
    AspNetUsers ||--o{ ConversationMembers : participates
    Conversations ||--o{ Messages : history
    ConversationMembers ||--o{ Messages : sends_as_member
    AspNetUsers ||--o{ Messages : sends
    Messages ||--o{ MessageReadReceipts : read
    AspNetUsers ||--o{ MessageReadReceipts : reads
    AspNetUsers ||--o{ Stories : authors
    Stories ||--o{ StoryMedia : media
    MediaAssets ||--o{ StoryMedia : stores
    Stories ||--o{ StoryViews : views
    AspNetUsers ||--o{ StoryViews : viewer
    Posts ||--o{ ReelViews : views
    AspNetUsers ||--o{ ReelViews : viewer
    AspNetUsers ||--o{ Reports : reports
    AspNetUsers o|--o{ Reports : target_user
    Posts o|--o{ Reports : target_post
    Comments o|--o{ Reports : target_comment
    Reports ||--o{ ModerationActions : actions
    AspNetUsers ||--o{ ModerationActions : moderator
    AspNetUsers o|--o{ AuditLogs : actor
    AspNetUsers {
        uniqueidentifier Id PK
        nvarchar UserName
        nvarchar NormalizedUserName UK
        nvarchar Email
        nvarchar NormalizedEmail UK
        nvarchar DisplayName
        datetime2 CreatedAtUtc
        bit IsSuspended
    }
    AspNetRoles {
        uniqueidentifier Id PK
        nvarchar Name
        nvarchar NormalizedName UK
    }
    AspNetUserRoles {
        uniqueidentifier UserId PK,FK
        uniqueidentifier RoleId PK,FK
    }
    AspNetUserClaims {
        int Id PK
        uniqueidentifier UserId FK
    }
    AspNetRoleClaims {
        int Id PK
        uniqueidentifier RoleId FK
    }
    AspNetUserLogins {
        nvarchar LoginProvider PK
        nvarchar ProviderKey PK
        uniqueidentifier UserId FK
    }
    AspNetUserTokens {
        uniqueidentifier UserId PK,FK
        nvarchar LoginProvider PK
        nvarchar Name PK
    }
    AuthSessions {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK
        datetime2 CreatedAtUtc
        datetime2 AbsoluteExpiresAtUtc
        datetime2 RevokedAtUtc
        rowversion RowVersion
    }
    RefreshTokens {
        uniqueidentifier Id PK
        uniqueidentifier SessionId FK
        binary TokenHash UK
        uniqueidentifier FamilyId
        datetime2 CreatedAtUtc
        datetime2 ExpiresAtUtc
        datetime2 UsedAtUtc
        datetime2 RevokedAtUtc
        uniqueidentifier ReplacedById FK
        rowversion RowVersion
    }
    UserProfiles {
        uniqueidentifier UserId PK,FK
        uniqueidentifier AvatarAssetId FK
        nvarchar Bio
        nvarchar Website
        nvarchar Location
        datetime2 UpdatedAtUtc
        rowversion RowVersion
    }
    MediaAssets {
        uniqueidentifier Id PK
        uniqueidentifier OwnerUserId FK
        nvarchar StorageKey UK
        nvarchar ContentType
        bigint ByteLength
        tinyint ProcessingStatus
        datetime2 CreatedAtUtc
        rowversion RowVersion
    }
    UserFollows {
        uniqueidentifier FollowerId PK,FK
        uniqueidentifier FollowedId PK,FK
        datetime2 CreatedAtUtc
    }
    FollowRequests {
        uniqueidentifier Id PK
        uniqueidentifier RequesterId FK,UK
        uniqueidentifier TargetId FK,UK
        datetime2 CreatedAtUtc
    }
    UserSettings {
        uniqueidentifier UserId PK,FK
        bit IsPrivate
        nvarchar Theme
        datetime2 UpdatedAtUtc
        rowversion RowVersion
    }
    UserBlocks {
        uniqueidentifier BlockerId PK,FK
        uniqueidentifier BlockedId PK,FK
        datetime2 CreatedAtUtc
    }
    Posts {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK
        nvarchar Caption
        datetime2 CreatedAtUtc
        datetime2 UpdatedAtUtc
        datetime2 ArchivedAtUtc
        datetime2 DeletedAtUtc
        rowversion RowVersion
    }
    PostMedia {
        uniqueidentifier Id PK
        uniqueidentifier PostId FK
        uniqueidentifier AssetId FK
        int Position
    }
    Hashtags {
        uniqueidentifier Id PK
        nvarchar Name
        nvarchar NormalizedName UK "Latin1_General_100_BIN2"
        datetime2 CreatedAtUtc
    }
    PostHashtags {
        uniqueidentifier PostId PK,FK
        uniqueidentifier HashtagId PK,FK
    }
    PostUserTags {
        uniqueidentifier PostId PK,FK
        uniqueidentifier TaggedUserId PK,FK
        datetime2 CreatedAtUtc
    }
    PostLikes {
        uniqueidentifier PostId PK,FK
        uniqueidentifier UserId PK,FK
        datetime2 CreatedAtUtc
    }
    SavedPosts {
        uniqueidentifier UserId PK,FK
        uniqueidentifier PostId PK,FK
        datetime2 CreatedAtUtc
    }
    Comments {
        uniqueidentifier Id PK
        uniqueidentifier PostId FK
        uniqueidentifier UserId FK
        uniqueidentifier ParentCommentId FK
        nvarchar Body
        datetime2 CreatedAtUtc
        datetime2 UpdatedAtUtc
        datetime2 DeletedAtUtc
        rowversion RowVersion
    }
    CommentLikes {
        uniqueidentifier CommentId PK,FK
        uniqueidentifier UserId PK,FK
        datetime2 CreatedAtUtc
    }
    Notifications {
        uniqueidentifier Id PK
        uniqueidentifier RecipientId FK
        uniqueidentifier ActorId FK
        tinyint Kind
        uniqueidentifier PostId FK
        uniqueidentifier CommentId FK
        uniqueidentifier MessageId FK
        bit IsRead
        datetime2 CreatedAtUtc
    }
    Conversations {
        uniqueidentifier Id PK
        tinyint Kind
        binary DirectPairKey UK
        datetime2 CreatedAtUtc
        datetime2 UpdatedAtUtc
    }
    ConversationMembers {
        uniqueidentifier ConversationId PK,FK
        uniqueidentifier UserId PK,FK
        datetime2 JoinedAtUtc
        datetime2 LeftAtUtc
    }
    Messages {
        uniqueidentifier Id PK
        uniqueidentifier ConversationId FK
        uniqueidentifier SenderId FK
        uniqueidentifier ClientMessageId
        nvarchar Body
        datetime2 CreatedAtUtc
        datetime2 DeletedAtUtc
    }
    MessageReadReceipts {
        uniqueidentifier MessageId PK,FK
        uniqueidentifier UserId PK,FK
        datetime2 ReadAtUtc
    }
    Stories {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK
        datetime2 CreatedAtUtc
        datetime2 ExpiresAtUtc
        datetime2 DeletedAtUtc
    }
    StoryMedia {
        uniqueidentifier Id PK
        uniqueidentifier StoryId FK
        uniqueidentifier AssetId FK
        int Position
        datetime2 CreatedAtUtc
    }
    StoryViews {
        uniqueidentifier StoryId PK,FK
        uniqueidentifier ViewerId PK,FK
        datetime2 ViewedAtUtc
    }
    ReelViews {
        uniqueidentifier PostId PK,FK
        uniqueidentifier ViewerId PK,FK
        datetime2 ViewedAtUtc
    }
    Reports {
        uniqueidentifier Id PK
        uniqueidentifier ReporterId FK
        tinyint TargetType
        uniqueidentifier TargetUserId FK
        uniqueidentifier TargetPostId FK
        uniqueidentifier TargetCommentId FK
        nvarchar Reason
        nvarchar Description
        tinyint Status
        datetime2 CreatedAtUtc
        datetime2 ResolvedAtUtc
        rowversion RowVersion
    }
    ModerationActions {
        uniqueidentifier Id PK
        uniqueidentifier ReportId FK
        uniqueidentifier ModeratorId FK
        tinyint ActionType
        nvarchar Note
        datetime2 CreatedAtUtc
    }
    AuditLogs {
        uniqueidentifier Id PK
        uniqueidentifier ActorId FK
        nvarchar EventType
        uniqueidentifier TargetId
        nvarchar TraceId
        datetime2 CreatedAtUtc
    }
    __EFMigrationsHistory {
        nvarchar MigrationId PK
        nvarchar ProductVersion
    }
```

The diagram shows identifying columns; full lengths, nullability, checks, defaults and indexes are in the [dictionary](06-DATABASE-DATA-DICTIONARY.md). Claim IDs are integer identities; user/role keys are GUIDs. Login/token key parts are length 128. Seven Identity tables and twenty-nine account/social tables form the 36 application tables, with independent EF history. Notifications, direct messaging, Stories, Reels and moderation are implemented; only explicitly deferred groups remain future scope. Installation evidence is recorded in the [execution report](26-TEST-EXECUTION-REPORT.md).

Phase 12 retains UQ_Hashtags_NormalizedName with binary ordinal collation and the reverse PostHashtags(HashtagId, PostId) index. Phase 15 adds the direct-pair, membership, message-history and read-receipt indexes plus the Notifications.MessageId relationship. Phase 16 adds expiry/order indexes, the StoryMedia asset lookup and the StoryViews viewer/time index. Phase 17 adds the ReelViews distinct-view key and viewer/time index; reels use Post Kind=1 and protected PostMedia. Phase 18 adds typed Reports target indexes/checks, ModerationActions report-history indexes and AuditLogs actor/time indexes; all moderation foreign keys use NO ACTION and report rows retain a rowversion for If-Match review. The new IX_Posts_Discovery_CreatedAtUtc_Id orders (CreatedAtUtc DESC, Id DESC), filtered to [DeletedAtUtc] IS NULL AND [ArchivedAtUtc] IS NULL. Shared application rules use NFKC display names, invariant-uppercase identity and a 100 UTF-16 code-unit bound. Caption ASCII # tokens and explicit tags form a deduplicated union of at most 30; hashtag normalization does not rewrite captions. Rowversion edits replace the post and associations atomically. Discovery separately excludes private posts for owners/followers, suspension and both block directions; these access rules are not additional ER relationships.

## Extended social model (current schema plus deferred additions)

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : has
    AspNetRoles ||--o{ AspNetUserRoles : grants
    AspNetUsers ||--o{ AspNetUserClaims : claims
    AspNetRoles ||--o{ AspNetRoleClaims : claims
    AspNetUsers ||--o{ AspNetUserLogins : logins
    AspNetUsers ||--o{ AspNetUserTokens : tokens
    AspNetUsers ||--o{ AuthSessions : sessions
    AuthSessions ||--o{ RefreshTokens : refreshes
    AspNetUsers ||--o{ MediaAssets : owns
    MediaAssets o|--o| UserProfiles : avatar
    MediaAssets ||--o{ PostMedia : post_asset
    MediaAssets ||--o{ StoryMedia : story_asset
    RefreshTokens o|--o| RefreshTokens : replacement
    AspNetUsers ||--o| UserProfiles : profile
    AspNetUsers ||--o| UserSettings : settings
    AspNetUsers ||--o{ UserFollows : follower
    AspNetUsers ||--o{ UserFollows : followed
    AspNetUsers ||--o{ FollowRequests : requester
    AspNetUsers ||--o{ FollowRequests : target
    AspNetUsers ||--o{ UserBlocks : blocker
    AspNetUsers ||--o{ UserBlocks : blocked
    AspNetUsers ||--o{ Posts : authors
    Posts ||--o{ PostMedia : media
    Posts ||--o{ PostLikes : likes
    AspNetUsers ||--o{ PostLikes : reacts
    Posts ||--o{ SavedPosts : saved
    AspNetUsers ||--o{ SavedPosts : saves
    Posts ||--o{ PostUserTags : tags
    AspNetUsers ||--o{ PostUserTags : tagged
    Posts ||--o{ Comments : comments
    AspNetUsers ||--o{ Comments : authors
    Comments o|--o{ Comments : replies
    Comments ||--o{ CommentLikes : likes
    AspNetUsers ||--o{ CommentLikes : reacts
    Posts ||--o{ PostHashtags : categorized
    Hashtags ||--o{ PostHashtags : associated
    AspNetUsers ||--o{ Notifications : recipient
    AspNetUsers o|--o{ Notifications : actor
    Posts o|--o{ Notifications : post_event
    Comments o|--o{ Notifications : comment_event
    Messages o|--o{ Notifications : message_event
    Conversations ||--o{ ConversationMembers : members
    AspNetUsers ||--o{ ConversationMembers : participates
    Conversations ||--o{ Messages : history
    ConversationMembers ||--o{ Messages : sends_as_member
    AspNetUsers ||--o{ Messages : sends
    Messages ||--o{ MessageReadReceipts : read
    AspNetUsers ||--o{ MessageReadReceipts : reads
    AspNetUsers ||--o{ Stories : authors
    Stories ||--o{ StoryMedia : media
    Stories ||--o{ StoryViews : views
    AspNetUsers ||--o{ StoryViews : viewer
    Posts ||--o{ ReelViews : views
    AspNetUsers o|--o{ ReelViews : viewer
    AspNetUsers ||--o{ Reports : reports
    AspNetUsers o|--o{ Reports : reported_user
    Posts o|--o{ Reports : reported_post
    Comments o|--o{ Reports : reported_comment
    Reports ||--o{ ModerationActions : reviewed
    AspNetUsers ||--o{ ModerationActions : moderator
    AspNetUsers o|--o{ AuditLogs : actor
    AspNetUsers {
        guid Id PK
    }
    AspNetRoles {
        guid Id PK
    }
    AspNetUserRoles {
        guid UserId PK
        guid RoleId PK
    }
    AspNetUserClaims {
        int Id PK
        guid UserId FK
    }
    AspNetRoleClaims {
        int Id PK
        guid RoleId FK
    }
    AspNetUserLogins {
        string LoginProvider PK
        string ProviderKey PK
        guid UserId FK
    }
    AspNetUserTokens {
        guid UserId PK
        string LoginProvider PK
        string Name PK
    }
    RefreshTokens {
        guid Id PK
        guid SessionId FK
        guid ReplacedById FK
    }
    UserProfiles {
        guid UserId PK
        guid AvatarAssetId FK
    }
    UserSettings {
        guid UserId PK
    }
    UserFollows {
        guid FollowerId PK
        guid FollowedId PK
    }
    FollowRequests {
        guid Id PK
        guid RequesterId FK
        guid TargetId FK
    }
    UserBlocks {
        guid BlockerId PK
        guid BlockedId PK
    }
    AuthSessions {
        guid Id PK
        guid UserId FK
    }
    MediaAssets {
        guid Id PK
        guid OwnerUserId FK
    }
    Posts {
        guid Id PK
        guid UserId FK
    }
    PostMedia {
        guid Id PK
        guid PostId FK
        guid AssetId FK
    }
    PostLikes {
        guid PostId PK
        guid UserId PK
    }
    SavedPosts {
        guid PostId PK
        guid UserId PK
    }
    PostUserTags {
        guid PostId PK
        guid TaggedUserId PK
    }
    Comments {
        guid Id PK
        guid PostId FK
        guid UserId FK
        guid ParentCommentId FK
    }
    CommentLikes {
        guid CommentId PK
        guid UserId PK
    }
    Hashtags {
        guid Id PK
    }
    PostHashtags {
        guid PostId PK
        guid HashtagId PK
    }
    Notifications {
        guid Id PK
        guid RecipientId FK
        guid ActorId FK
        guid PostId FK
    }
    Conversations {
        guid Id PK
    }
    ConversationMembers {
        guid ConversationId PK
        guid UserId PK
    }
    Messages {
        guid Id PK
        guid ConversationId FK
        guid SenderId FK
    }
    MessageReadReceipts {
        guid MessageId PK
        guid UserId PK
    }
    Stories {
        guid Id PK
        guid UserId FK
    }
    StoryMedia {
        guid Id PK
        guid StoryId FK
        guid AssetId FK
    }
    StoryViews {
        guid StoryId PK
        guid ViewerId PK
    }
    ReelViews {
        guid Id PK
        guid PostId FK
        guid ViewerId FK
    }
    Reports {
        guid Id PK
        guid ReporterId FK
        guid TargetUserId FK
        guid TargetPostId FK
    }
    ModerationActions {
        guid Id PK
        guid ReportId FK
        guid ModeratorId FK
    }
    AuditLogs {
        guid Id PK
        guid ActorId FK
    }
```

Diagram fields summarize identifiers only; full lengths, nullability, checks, defaults and indexes are in the dictionary. Reports have exactly one nullable typed target; a check prevents multiple or missing targets. Reels are Posts with Kind=Reel, not a parallel ownership model. MessageAttachments and group features are deferred until explicitly required.


