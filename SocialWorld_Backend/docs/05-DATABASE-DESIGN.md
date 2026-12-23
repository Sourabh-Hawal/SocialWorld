# SQL Server database design

Schema definition, 2 December 2026: thirteen authoritative EF migrations through `20261201114143_ReportingModeration` define 36 application tables and 61 NO ACTION foreign keys, plus migration history. Phase 18 adds Reports, ModerationActions and AuditLogs around typed target integrity, confidential review and auditable moderation decisions. Installation and verification results are recorded in the [execution report](26-TEST-EXECUTION-REPORT.md).

## Implemented account foundation

SocialWorldDb runs on `(localdb)\MSSQLLocalDB`, SQL Server 17.0.4025.3, Windows authentication, actual database compatibility 170. EF uses SQL generation compatibility 160. The schema contains seven Identity tables; AuthSessions, RefreshTokens, UserProfiles, MediaAssets, UserFollows, FollowRequests, UserSettings, UserBlocks; Posts, PostMedia, Hashtags, PostHashtags, PostUserTags; PostLikes, Comments, CommentLikes, SavedPosts; Notifications; Conversations, ConversationMembers, Messages, MessageReadReceipts; Stories, StoryMedia, StoryViews and ReelViews; Reports, ModerationActions and AuditLogs; plus `__EFMigrationsHistory`. The Phase 18 catalog has 36 application tables and 61 foreign keys. Theme, notification, messaging, story, reel and moderation indexes remain installed.

Identity schema V1 deliberately excludes opt-in passkeys. GUID user/role identifiers, integer identity claim keys and framework composite association keys are retained. Login/token key components are nvarchar(128); PhoneNumber is nullable nvarchar(256). Required usernames have 3-30 ASCII letters/digits/underscore checks, normalized usernames are uppercase, email fields are required/nonblank/bounded to 256, and DisplayName is required/nonblank/bounded to 80. SQL normalized username/email/role indexes enforce uniqueness.

All foundation foreign keys use NO ACTION; the schema through Phase 18 has 61 foreign keys. The account foundation has eight named checks, seven named defaults and seven non-primary indexes. CreatedAtUtc defaults to SYSUTCDATETIME() in datetime2(7); EF restores DateTimeKind.Utc when reading and rejects explicitly supplied non-UTC values when writing. SQL datetime2 itself stores no timezone marker. Identity ConcurrencyStamp is the account/role concurrency token; mutable posts, comments and reports use rowversion.

The migration seeds only User, Moderator and Admin roles with stable IDs/stamps. No accounts, passwords, memberships, sessions or social records are seeded. EF and generated SQL installation/rerun paths are the two supported installers; dependent cleanup and future account erasure remain deliberate transactions. See [actual dictionary](06-DATABASE-DATA-DICTIONARY.md), [current ERD](23-DATABASE-ERD.md) and [installation guide](07-DATABASE-SCRIPTS-GUIDE.md).

## Conventions

Database: SocialWorldDb. Use IdentityUser<Guid>/IdentityRole<Guid>; account/domain entity identifiers map to uniqueidentifier. Composite keys identify pure associations. Identity claims use their framework integer keys. Use datetime2(7) UTC timestamps, bounded nvarchar for user text, bit flags, small integers for fixed enumerations, bigint for view totals if aggregated, and rowversion for contested mutable entities.

Infrastructure owns the Identity persistence model. Business entities refer to account GUIDs without inheriting Identity types. Identity is the only authentication account source. UserProfiles is a one-to-one extension for profile content; UserSettings contains privacy/preferences.

## Table groups and ownership (current schema)

| Owning phase | Tables |
|---|---|
| 2: account foundation, implemented | AspNetUsers, AspNetRoles, AspNetUserRoles, AspNetUserClaims, AspNetRoleClaims, AspNetUserLogins, AspNetUserTokens |
| 5: authentication, implemented | AuthSessions, RefreshTokens |
| 6: profiles, implemented | UserProfiles, MediaAssets |
| 7: relationships, implemented | UserFollows, FollowRequests, minimal UserSettings.IsPrivate |
| 8: privacy, implemented | UserSettings.Theme, UserBlocks |
| 9: posts/media, implemented | Posts, PostMedia, Hashtags, PostHashtags, PostUserTags |
| 11: interactions, implemented | PostLikes, Comments, CommentLikes, SavedPosts |
| 12: discovery schema changes | Hashtags.NormalizedName collation and Posts discovery index; existing tables reused |
| 14: notifications | Notifications |
| 15: messaging | Conversations, ConversationMembers, Messages, MessageReadReceipts |
| 16: stories | Stories, StoryMedia, StoryViews |
| 17: reels | ReelViews; reuse Posts with Kind=Reel and PostMedia video metadata |
| 18: reporting and moderation, implemented | Reports, ModerationActions, AuditLogs |
| 19: administration | No additional tables committed; administrative controls build on the existing account, moderation and audit schema |

MessageAttachments remains future scope rather than a mandatory unused table. One-to-one conversations are modeled with explicit membership to permit later groups. Reels reuse content ownership, caption, hashtags, reactions and saves; their upload/view API constrains Kind and media format. Reports use one nullable target FK selected by `TargetType`; moderation actions close a report while preserving the report row, and audit logs retain actor/event/target/trace metadata without credentials or report descriptions.

## Relationships, constraints and indexes

User profile/settings share the account PK. AvatarAssetId has filtered uniqueness when nonnull; its asset must belong to that account. Relationship rows contain source and destination account FKs with composite uniqueness and source != destination checks. FollowRequests has one pending row per ordered pair and no status column; approval deletes it with a condition on the recipient and creates UserFollows in the same transaction, and decline or cancel deletes it. A missing UserSettings row means a public account.

MediaAssets holds validated byte/type/dimension/storage metadata and staging state. Avatars/PostMedia/StoryMedia reference assets. PostMedia belongs to Posts, with unique (PostId, Position). Pure likes/saves/tags/hashtag associations have composite PKs. Comment.ParentCommentId is optional; replies must belong to the same PostId, using a composite FK against (Id, PostId). Hashtags.NormalizedName is unique. ConversationMembers uses (ConversationId, UserId). MessageReadReceipts uses (MessageId, UserId) and service membership checks. StoryViews uses (StoryId, ViewerId). Reports use typed nullable target FKs with exactly one target and a matching TargetType check.

Identity normalized username and email use unique indexes; normalized email is unique and required at registration, unlike the framework's default nonunique email index. Foreign keys use NO ACTION for user/content references to avoid SQL Server multiple cascade paths. Account erasure is an explicit workflow; child association cleanup is deliberate and transactional. Do not cascade-delete messages, reports or audit evidence silently. `Reports` also enforce allowed target/status values, exactly one target matching its type, a nonblank bounded reason and a resolved timestamp for closed reports. `ModerationActions` allow only dismiss/remove decisions and `AuditLogs` use bounded event and trace fields.

Existing query indexes include Posts(UserId, CreatedAtUtc DESC, Id DESC), Comments(PostId, CreatedAtUtc, Id), the inverse follow index and PostHashtags(HashtagId, PostId). Phase 12 adds IX_Posts_Discovery_CreatedAtUtc_Id on (CreatedAtUtc DESC, Id DESC), filtered to DeletedAtUtc IS NULL AND ArchivedAtUtc IS NULL. Hashtags.NormalizedName retains UQ_Hashtags_NormalizedName and uses Latin1_General_100_BIN2, matching the application's ordinal canonical identity. Phase 15 adds UQ_Conversations_DirectPairKey, IX_ConversationMembers_UserId_LeftAtUtc_ConversationId, IX_Messages_ConversationId_CreatedAtUtc_Id and IX_MessageReadReceipts_UserId_ReadAtUtc_MessageId. Username prefix lookup reuses UserNameIndex; no additional user index is introduced. Representative execution plans and large-data profiling remain Phase 20 work.

## Phase 12 hashtag identity and discovery

Shared HashtagRules applies Unicode NFKC, strips at most one optional normalized leading #, then validates the stored display name. Fullwidth # is accepted in explicit tags and hashtag routes. A token starts with a Unicode letter, number or underscore; subsequent combining marks are also allowed. Display and invariant-uppercase normalized identity are each bounded to 1-100 UTF-16 code units. Ill-formed UTF-16, repeated hash prefixes and invalid characters are validation failures. Existing ASCII uppercase identities remain valid; the migration does not rewrite existing captions, tag names or links.

New post writes extract ASCII # tokens at Unicode word boundaries from captions, combine them with explicit tags and deduplicate by ordinal normalized identity. The union permits at most 30 distinct hashtags; the existing explicit-list bound of 30 entries also remains. Tokens are never truncated. Hashtag normalization does not rewrite the caption. Post edits lock the post row before checking its rowversion and replace the caption, hashtags and user tags within one transaction. Guarded hashtag inserts acquire normalized-key locks in stable ordinal order so concurrent posts share one canonical tag.

Discovery posts and hashtag counts include only currently public, active, nonarchived, nondeleted posts visible to the caller. Private posts are excluded even for their owner or an accepted follower. Both block directions and suspension apply. Basic private-account identity can appear in user search, while private avatars, posts and tag contributions are suppressed. Discovery uses protected collection/query/viewer/limit-bound keyset cursors, with default 20 and maximum 50 rows. Display-name and caption substring predicates can still scan; this index is not a full-text search engine.

## Transactions, concurrency and lifecycle

Persist related business changes atomically. Constraints resolve duplicate follow/like/save races; map expected SQL duplicate errors to documented idempotent responses. Mutable profile/post/report rows use rowversion checks, surfaced as ETags/If-Match or explicit version DTOs. AuthSessions provides an indexed, server-authoritative revocation check. RefreshTokens belongs to a session. Nullable ReplacedById is filtered unique for an optional linear replacement chain; refresh-token rotation uses a conditional single-use update in a transaction, revokes the token family on reuse, and stores only a cryptographic hash.

Media and SQL cannot share a filesystem transaction: stage validated files, commit metadata, finalize via recoverable steps, and clean orphans with a bounded reconciliation job. Never publish metadata pointing to an inaccessible unfinished file.

Archive hides the author's post from ordinary views without destroying media. DeletedAtUtc implements content soft deletion; visibility queries enforce state. Retention and permanent erasure policies must be specified before cleanup deletes content. Security/audit logs are separate from app text and exclude credentials.

Phase 15 adds Notifications.MessageId with a NO ACTION FK to Messages, extends the notification check to Kind 8, and writes message notifications in the same transaction as the message. Phase 14 intentionally did not reference the absent table. Phase 7's minimal privacy flag precedes Phase 8's settings UI.

See the [database dictionary](06-DATABASE-DATA-DICTIONARY.md), [ERD](23-DATABASE-ERD.md) and [installation guide](07-DATABASE-SCRIPTS-GUIDE.md). Each later module must update all three plus generated SQL and integrity tests.

