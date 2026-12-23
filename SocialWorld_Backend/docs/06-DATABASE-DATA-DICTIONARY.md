Schema definition, 2 December 2026: thirteen migrations through `20261201114143_ReportingModeration` define 36 application tables and 61 foreign keys, all NO ACTION, plus migration history. Phase 12 changes Hashtags.NormalizedName to binary collation and adds the filtered Posts discovery-order index; Phase 15 adds messaging and notification MessageId; Phase 16 adds Stories, StoryMedia and StoryViews; Phase 17 adds ReelViews and permits Post Kind=Reel; Phase 18 adds Reports, ModerationActions and AuditLogs. Installation results are in the [execution report](26-TEST-EXECUTION-REPORT.md). The avatar composite foreign key and Identity schema V1 are unchanged. UQ means a unique index; IX means a query index. GUIDs are application-generated; UTC timestamp defaults are SYSUTCDATETIME() in datetime2(7).



Identity is the only account store. The [database design](05-DATABASE-DESIGN.md) and generated migration own the actual account checks/indexes/delete/concurrency/audit rules. No migration seeds account passwords or grants administrative memberships. Browser tests create fictional accounts through Identity workflows. Current tables use Identity schema V1; passkeys are not enabled. Runtime DI must retain schema V1 and Stores.MaxLengthForKeys=128 until a reviewed migration changes that contract.

## AspNetUsers

Identity accounts; owner of all account-linked records.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| UserName | nvarchar(30) | No | â€” | â€” | User Name |
| NormalizedUserName | nvarchar(30) | No | â€” | UQ | Normalized User Name |
| Email | nvarchar(256) | No | â€” | â€” | Email |
| NormalizedEmail | nvarchar(256) | No | â€” | UQ | Normalized Email |
| EmailConfirmed | bit | No | 0 | â€” | Email Confirmed |
| PasswordHash | nvarchar(max) | Yes | â€” | â€” | Password Hash |
| SecurityStamp | nvarchar(max) | Yes | â€” | â€” | Security Stamp |
| ConcurrencyStamp | nvarchar(max) | Yes | â€” | â€” | Concurrency Stamp |
| PhoneNumber | nvarchar(256) | Yes | - | - | Phone Number |
| PhoneNumberConfirmed | bit | No | 0 | â€” | Phone Number Confirmed |
| TwoFactorEnabled | bit | No | 0 | â€” | Two Factor Enabled |
| LockoutEnd | datetimeoffset | Yes | â€” | â€” | Lockout End |
| LockoutEnabled | bit | No | 1 | â€” | Lockout Enabled |
| AccessFailedCount | int | No | 0 | â€” | Access Failed Count |
| DisplayName | nvarchar(80) | No | â€” | â€” | Display Name |
| CreatedAtUtc | datetime2(7) | No | SYSUTCDATETIME() | named default | Creation in UTC; EF rejects explicit non-UTC writes and restores UTC kind on reads |
| IsSuspended | bit | No | 0 | â€” | Is Suspended |

## AspNetRoles

Normalized User/Moderator/Admin roles.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| Name | nvarchar(256) | No | â€” | â€” | Name |
| NormalizedName | nvarchar(256) | No | â€” | UQ | Normalized Name |
| ConcurrencyStamp | nvarchar(max) | Yes | â€” | â€” | Concurrency Stamp |

## AspNetUserRoles

Many-to-many account role membership.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| UserId | uniqueidentifier | No | â€” | PK,FK AspNetUsers | User Id |
| RoleId | uniqueidentifier | No | â€” | PK,FK AspNetRoles | Role Id |

## AspNetUserClaims

Identity-managed user claims.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| Id | int | No | IDENTITY | PK | Id |
| UserId | uniqueidentifier | No | â€” | FK AspNetUsers | User Id |
| ClaimType | nvarchar(max) | Yes | â€” | â€” | Claim Type |
| ClaimValue | nvarchar(max) | Yes | â€” | â€” | Claim Value |

## AspNetRoleClaims

Identity-managed role claims.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| Id | int | No | IDENTITY | PK | Id |
| RoleId | uniqueidentifier | No | â€” | FK AspNetRoles | Role Id |
| ClaimType | nvarchar(max) | Yes | â€” | â€” | Claim Type |
| ClaimValue | nvarchar(max) | Yes | â€” | â€” | Claim Value |

## AspNetUserLogins

Identity-compatible external login mapping; no provider enabled initially.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| LoginProvider | nvarchar(128) | No | â€” | PK | Login Provider |
| ProviderKey | nvarchar(128) | No | â€” | PK | Provider Key |
| ProviderDisplayName | nvarchar(max) | Yes | â€” | â€” | Provider Display Name |
| UserId | uniqueidentifier | No | â€” | FK AspNetUsers | User Id |

## AspNetUserTokens

Framework provider tokens; not a duplicate refresh-token store.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| UserId | uniqueidentifier | No | â€” | PK,FK AspNetUsers | User Id |
| LoginProvider | nvarchar(128) | No | â€” | PK | Login Provider |
| Name | nvarchar(128) | No | â€” | PK | Name |
| Value | nvarchar(max) | Yes | â€” | â€” | Value |

## Implemented baseline constraint and history inventory

AspNetUsers has six checks: CK_AspNetUsers_UserName (3-30 ASCII letters/digits/underscore), CK_AspNetUsers_NormalizedUserName (same length/uppercase ASCII set), CK_AspNetUsers_Email, CK_AspNetUsers_NormalizedEmail and CK_AspNetUsers_DisplayName (nonblank after trimming ordinary spaces), and CK_AspNetUsers_AccessFailedCount (>= 0). AspNetRoles has CK_AspNetRoles_Name and CK_AspNetRoles_NormalizedName (nonblank after trimming ordinary spaces). Full email syntax and broader application validation belong to Phase 5.

Seven named defaults use `DF_AspNetUsers_<Column>`: CreatedAtUtc=SYSUTCDATETIME(), IsSuspended=0, EmailConfirmed=0, PhoneNumberConfirmed=0, TwoFactorEnabled=0, LockoutEnabled=1 and AccessFailedCount=0. Other columns have no SQL defaults. The EF ApplicationUser constructor also enables lockout.

Seven non-primary indexes: unique UserNameIndex(NormalizedUserName), EmailIndex(NormalizedEmail) and RoleNameIndex(NormalizedName), all unfiltered; IX_AspNetUserClaims_UserId, IX_AspNetRoleClaims_RoleId, IX_AspNetUserLogins_UserId and IX_AspNetUserRoles_RoleId are nonunique. The user-role PK is (UserId, RoleId); external-login PK is (LoginProvider, ProviderKey); token PK is (UserId, LoginProvider, Name). Claims IDs are int IDENTITY(1,1).

Each UserId/RoleId FK listed in the first seven tables uses NO ACTION for delete/update; there are six FKs in total. User/role ConcurrencyStamp is nullable nvarchar(max) and remains the Identity optimistic concurrency token; no rowversion is present in this baseline. The actual Identity stores rotate the stamp on update. SQL writers must provide UTC instants for datetime2, which cannot retain DateTimeKind; the EF write/read converter adds that application-side guard.

Stable role rows are User/USER (`8b5bf53c-55fb-4a02-a3b9-c8d0a1daebd1`, stamp `socialworld-role-user-v1`), Moderator/MODERATOR (`c4d7d2f2-6c82-48b6-bb4c-9a0c20f3f822`, stamp `socialworld-role-moderator-v1`) and Admin/ADMIN (`eab95e8d-f1d4-4705-9d65-caf46ed949c4`, stamp `socialworld-role-admin-v1`). Supplemental role seeding preserves existing stamps and memberships and refuses role identity collisions.

EF also creates dbo.__EFMigrationsHistory: MigrationId nvarchar(150) NOT NULL PK; ProductVersion nvarchar(32) NOT NULL; no SQL defaults. It records 20261016123309_InitialAccounts / 10.0.13. It is tooling metadata, separate from the seven account tables. Read-only [reference queries](../database/README.md) expose the installed definitions.

## Implemented Phase 5.1 session tables

`AuthSessions` and `RefreshTokens` are installed by migration `20261030060025_AuthSessionsAndRefreshTokens`. They store server-side session state and refresh-token hashes only. Their SQL checks, indexes, foreign keys and rowversion columns are verified by the Phase 5.1 integration tests. The table definitions below are the authoritative model through Phase 18; each section names the migration that introduced it where that context matters.

## AuthSessions

Server-authoritative active session for immediate revocation.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| UserId | uniqueidentifier | No | â€” | FK AspNetUsers,IX | User Id |
| CreatedAtUtc | datetime2(7) | No | UTC | â€” | Created At Utc |
| AbsoluteExpiresAtUtc | datetime2(7) | No | â€” | â€” | Absolute Expires At Utc |
| RevokedAtUtc | datetime2(7) | Yes | â€” | â€” | Revoked At Utc |
| RowVersion | rowversion | No | generated | â€” | Row Version |

## RefreshTokens

Hashed, single-use refresh credential families.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| SessionId | uniqueidentifier | No | â€” | FK AuthSessions | Session Id |
| TokenHash | binary(32) | No | â€” | UQ | Token Hash |
| FamilyId | uniqueidentifier | No | â€” | IX | Family Id |
| CreatedAtUtc | datetime2(7) | No | UTC | â€” | Created At Utc |
| ExpiresAtUtc | datetime2(7) | No | â€” | â€” | Expires At Utc |
| UsedAtUtc | datetime2(7) | Yes | â€” | â€” | Used At Utc |
| RevokedAtUtc | datetime2(7) | Yes | â€” | â€” | Revoked At Utc |
| ReplacedById | uniqueidentifier | Yes | â€” | FK RefreshTokens, filtered UQ | Replaced By Id |
| RowVersion | rowversion | No | generated | â€” | Row Version |

## UserProfiles

Implemented profile extension. Bio, website, and location reject empty strings. `AvatarAssetId` has a filtered unique index. `UpdatedAtUtc` defaults to `SYSUTCDATETIME()`. Post, follower, and following counts are not stored here.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| UserId | uniqueidentifier | No | â€” | PK,FK AspNetUsers | User Id |
| Bio | nvarchar(500) | Yes | â€” | â€” | Bio |
| Website | nvarchar(2048) | Yes | â€” | â€” | Website |
| Location | nvarchar(100) | Yes | â€” | â€” | Location |
| AvatarAssetId | uniqueidentifier | Yes | â€” | FK MediaAssets, filtered UQ | Avatar Asset Id |
| UpdatedAtUtc | datetime2(7) | No | UTC | â€” | Updated At Utc |
| RowVersion | rowversion | No | generated | â€” | Row Version |

## UserSettings

Implemented by `20261112091108_FollowSystem` and extended by `20261117074345_PrivacyAndBlocking`. An account without a row is public, and registration does not create a row. `Theme` is `system`, `light`, or `dark` (`CK_UserSettings_Theme`, `DF_UserSettings_Theme`). Notification and other preferences remain later modules.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| UserId | uniqueidentifier | No | â€” | PK,FK AspNetUsers | User Id |
| IsPrivate | bit | No | 0 (`DF_UserSettings_IsPrivate`) | â€” | Is Private |
| Theme | nvarchar(10) | No | `system` (`DF_UserSettings_Theme`) | CK system/light/dark | Theme |
| UpdatedAtUtc | datetime2(7) | No | `SYSUTCDATETIME()` | â€” | Updated At Utc |
| RowVersion | rowversion | No | generated | â€” | Row Version |

## UserFollows

Implemented by `20261112091108_FollowSystem`. Approved directed account relationship. `PK_UserFollows` (FollowerId, FollowedId) rejects duplicates; `CK_UserFollows_NotSelf` rejects a self-follow. `IX_UserFollows_FollowedId_CreatedAtUtc` (FollowedId, CreatedAtUtc, FollowerId) serves follower lists and counts; `IX_UserFollows_FollowerId_CreatedAtUtc` (FollowerId, CreatedAtUtc, FollowedId) serves following lists. `FK_UserFollows_AspNetUsers_FollowerId` and `FK_UserFollows_AspNetUsers_FollowedId` are NO ACTION.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| FollowerId | uniqueidentifier | No | â€” | PK,FK AspNetUsers | Follower Id |
| FollowedId | uniqueidentifier | No | â€” | PK,FK AspNetUsers | Followed Id |
| CreatedAtUtc | datetime2(7) | No | `SYSUTCDATETIME()` (`DF_UserFollows_CreatedAtUtc`) | â€” | Created At Utc |

## FollowRequests

Implemented by `20261112091108_FollowSystem`. Pending requests only: approval deletes the row and inserts the `UserFollows` row in the same transaction, and decline or cancel deletes the row. `UQ_FollowRequests_RequesterId_TargetId` allows one pending request per ordered pair; `CK_FollowRequests_NotSelf` rejects a self-request. `IX_FollowRequests_TargetId_CreatedAtUtc` (TargetId, CreatedAtUtc, Id) serves the recipient's list. Both foreign keys are NO ACTION.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| RequesterId | uniqueidentifier | No | â€” | FK AspNetUsers,UQ pair | Requester Id |
| TargetId | uniqueidentifier | No | â€” | FK AspNetUsers,UQ pair, IX | Target Id |
| CreatedAtUtc | datetime2(7) | No | `SYSUTCDATETIME()` (`DF_FollowRequests_CreatedAtUtc`) | â€” | Created At Utc |

Deviation from the earlier proposal: `Status`, `UpdatedAtUtc`, and `RowVersion` were not created. A row exists only while the request is pending, so there is no lifecycle state to version. Approval is guarded by a conditional delete on the request id and the recipient, not by `If-Match`, so concurrent approvals have one winner and the rest get 404.

## UserBlocks

Implemented by `20261117074345_PrivacyAndBlocking`. Directed blocking with bidirectional hide for the other account. `PK_UserBlocks` (BlockerId, BlockedId) rejects duplicates; `CK_UserBlocks_NotSelf` rejects self-blocks. `IX_UserBlocks_BlockerId_CreatedAtUtc` (BlockerId, CreatedAtUtc, BlockedId) serves the owner's list; `IX_UserBlocks_BlockedId_BlockerId` (BlockedId, BlockerId) serves reverse lookups. Both foreign keys are NO ACTION. Blocking deletes both-direction follows and requests; unblocking does not restore them.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| BlockerId | uniqueidentifier | No | â€” | PK,FK AspNetUsers | Blocker Id |
| BlockedId | uniqueidentifier | No | â€” | PK,FK AspNetUsers | Blocked Id |
| CreatedAtUtc | datetime2(7) | No | `SYSUTCDATETIME()` (`DF_UserBlocks_CreatedAtUtc`) | â€” | Created At Utc |

## MediaAssets

Implemented protected asset metadata for avatars, image posts and Stories. `(Id, OwnerUserId)` is an alternate key. `StorageKey` is unique and server-generated. `ProcessingStatus` is 0 staged or 1 finalized. `ByteLength` must be positive. Width and height are null or positive. Duration is null or non-negative. `CreatedAtUtc` defaults to `SYSUTCDATETIME()`.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| OwnerUserId | uniqueidentifier | No | â€” | FK AspNetUsers | Owner User Id |
| StorageKey | nvarchar(260) | No | â€” | UQ | Storage Key |
| ContentType | nvarchar(100) | No | â€” | â€” | Content Type |
| ByteLength | bigint | No | â€” | positive | Byte Length |
| Width | int | Yes | â€” | positive | Width |
| Height | int | Yes | â€” | positive | Height |
| DurationSeconds | decimal(8,2) | Yes | â€” | nonnegative | Duration Seconds |
| ProcessingStatus | tinyint | No | 0 staged | â€” | Processing Status |
| CreatedAtUtc | datetime2(7) | No | UTC | â€” | Created At Utc |
| RowVersion | rowversion | No | generated | â€” | Row Version |

## Posts

Implemented image and reel content envelope. Kind=0 is image; Kind=1 is reel with one approved video PostMedia asset and duration metadata. IX_Posts_UserId_CreatedAtUtc orders (UserId ASC, CreatedAtUtc DESC, Id DESC). Phase 12 adds IX_Posts_Discovery_CreatedAtUtc_Id on (CreatedAtUtc DESC, Id DESC), filtered to [DeletedAtUtc] IS NULL AND [ArchivedAtUtc] IS NULL. Rowversion protects author edits; the caption and association replacement commit together after an update-lock version check. Discovery additionally excludes private owners and applies current caller access rules.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| UserId | uniqueidentifier | No | â€” | FK AspNetUsers,IX | User Id |
| Kind | tinyint | No | 0 image | CHECK 0 or 1 | Image or Reel |
| Caption | nvarchar(2200) | Yes | â€” | â€” | Caption |
| Location | nvarchar(100) | Yes | â€” | â€” | Location |
| CreatedAtUtc | datetime2(7) | No | UTC | â€” | Created At Utc |
| UpdatedAtUtc | datetime2(7) | No | UTC | â€” | Updated At Utc |
| ArchivedAtUtc | datetime2(7) | Yes | â€” | â€” | Archived At Utc |
| DeletedAtUtc | datetime2(7) | Yes | â€” | â€” | Deleted At Utc |
| RowVersion | rowversion | No | generated | â€” | Row Version |

## PostMedia

Ordered metadata; bytes stay outside SQL/source.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| PostId | uniqueidentifier | No | â€” | FK Posts,UQ position | Post Id |
| AssetId | uniqueidentifier | No | â€” | FK MediaAssets,UQ with PostId | Asset Id |
| Position | int | No | â€” | UQ with PostId | Position |
| AltText | nvarchar(500) | Yes | â€” | â€” | Alt Text |
| CreatedAtUtc | datetime2(7) | No | UTC | â€” | Created At Utc |

## PostLikes

Implemented in Phase 11. Composite PK (PostId, UserId) prevents duplicates; index (PostId, CreatedAtUtc DESC, UserId DESC) supports liker pagination. CreatedAtUtc has a named SYSUTCDATETIME() default.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| PostId | uniqueidentifier | No | â€” | PK,FK Posts | Post Id |
| UserId | uniqueidentifier | No | â€” | PK,FK AspNetUsers | User Id |
| CreatedAtUtc | datetime2(7) | No | UTC | â€” | Created At Utc |

## SavedPosts

Implemented in Phase 11. Composite PK (UserId, PostId) and index (UserId, CreatedAtUtc DESC, PostId DESC). CreatedAtUtc has a named SYSUTCDATETIME() default. The API reads only the current caller and rechecks live post access.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| PostId | uniqueidentifier | No | â€” | PK,FK Posts | Post Id |
| UserId | uniqueidentifier | No | â€” | PK,FK AspNetUsers | User Id |
| CreatedAtUtc | datetime2(7) | No | UTC | â€” | Created At Utc |

## PostUserTags

Tagged accounts on posts; consent/access rules apply.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| PostId | uniqueidentifier | No | â€” | PK,FK Posts | Post Id |
| TaggedUserId | uniqueidentifier | No | â€” | PK,FK AspNetUsers | Tagged User Id |
| CreatedAtUtc | datetime2(7) | No | UTC | â€” | Created At Utc |

## Comments

Implemented in Phase 11. PK Id and alternate key (Id, PostId). Composite FK (ParentCommentId, PostId) references (Id, PostId), enforcing same-post parents; self-parent rows are rejected. The API allows one reply level. Body is trimmed plain text, 1-2000 UTF-16 code units. SQL rejects blank active bodies; deletion clears Body and sets DeletedAtUtc. CreatedAtUtc/UpdatedAtUtc have named UTC defaults. RowVersion protects edits. Index (PostId, CreatedAtUtc, Id) supports keyset reads.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| Id | uniqueidentifier | No | â€” | PK,UQ with PostId | Id |
| PostId | uniqueidentifier | No | â€” | PK,FK Posts,IX | Post Id |
| UserId | uniqueidentifier | No | â€” | FK AspNetUsers | User Id |
| ParentCommentId | uniqueidentifier | Yes | â€” | FK Comments with PostId | Parent Comment Id |
| Body | nvarchar(2000) | No | â€” | â€” | Body |
| CreatedAtUtc | datetime2(7) | No | UTC | â€” | Created At Utc |
| UpdatedAtUtc | datetime2(7) | No | UTC | â€” | Updated At Utc |
| DeletedAtUtc | datetime2(7) | Yes | â€” | â€” | Deleted At Utc |
| RowVersion | rowversion | No | generated | â€” | Row Version |

## CommentLikes

Implemented in Phase 11. Composite PK (CommentId, UserId) prevents duplicate comment likes. CreatedAtUtc has a named SYSUTCDATETIME() default. CommentId and UserId have NO ACTION foreign keys.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| CommentId | uniqueidentifier | No | â€” | PK,FK Comments | Comment Id |
| MessageId | uniqueidentifier | Yes | â€” | FK Messages | Message Id |
| UserId | uniqueidentifier | No | â€” | PK,FK AspNetUsers | User Id |
| CreatedAtUtc | datetime2(7) | No | UTC | â€” | Created At Utc |

## Hashtags

Implemented normalized discovery terms. Name is the Unicode NFKC display spelling; NormalizedName is its invariant-uppercase ordinal identity, with Latin1_General_100_BIN2 collation and UQ_Hashtags_NormalizedName. After NFKC, one optional leading # is removed, including a normalized fullwidth hash. Both values are 1-100 UTF-16 code units. The first character is a Unicode letter, number or underscore; combining marks may continue a token. Invalid UTF-16 or duplicate hash prefixes are rejected by the shared application rules. Existing ASCII uppercase keys remain valid; Phase 12 does not backfill historical captions or rewrite stored tags.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| Name | nvarchar(100) | No | â€” | â€” | Name |
| NormalizedName | nvarchar(100) | No | â€” | UQ, Latin1_General_100_BIN2 | Invariant-uppercase canonical identity |
| CreatedAtUtc | datetime2(7) | No | UTC | â€” | Created At Utc |

## PostHashtags

Implemented post-to-hashtag association. Composite PK (PostId, HashtagId) prevents duplicates; IX_PostHashtags_HashtagId_PostId supports reverse lookup. Post create/edit combines explicit tags with ASCII # tokens extracted at Unicode word boundaries in the caption, deduplicates canonical keys and allows at most 30 distinct tags. The existing explicit input-list limit is also 30. Original caption text is preserved by hashtag normalization. Edits replace links atomically with the versioned post; guarded inserts in canonical-key order share one Hashtags row across concurrent posts. Public discovery counts only eligible current posts and never exposes private contributions through the association table.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| PostId | uniqueidentifier | No | â€” | PK,FK Posts | Post Id |
| HashtagId | uniqueidentifier | No | â€” | PK,FK Hashtags | Hashtag Id |

## Notifications

Persistent recipient events; delivery rechecks visibility. Phase 14 introduced social events and Phase 15 adds message events. Kind values: Follow=1, FollowRequest=2, FollowApproved=3, PostLike=4, Comment=5, Reply=6, PostTag=7, Message=8.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| RecipientId | uniqueidentifier | No | â€” | FK AspNetUsers,IX | Recipient Id |
| ActorId | uniqueidentifier | Yes | â€” | FK AspNetUsers | Actor Id |
| Kind | tinyint | No | â€” | CK 1-8 | Kind |
| PostId | uniqueidentifier | Yes | â€” | FK Posts | Post Id |
| CommentId | uniqueidentifier | Yes | â€” | FK Comments | Comment Id |
| MessageId | uniqueidentifier | Yes | â€” | FK Messages | Message Id |
| IsRead | bit | No | 0 | â€” | Is Read |
| CreatedAtUtc | datetime2(7) | No | UTC | â€” | Created At Utc |



## Conversations

Direct now, extensible membership for groups later.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| Kind | tinyint | No | 0 direct | â€” | Kind |
| DirectPairKey | binary(32) | Yes | â€” | filtered UQ | Direct Pair Key |
| CreatedAtUtc | datetime2(7) | No | UTC | â€” | Created At Utc |
| UpdatedAtUtc | datetime2(7) | No | UTC | â€” | Updated At Utc |

## ConversationMembers

Authorized participants.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| ConversationId | uniqueidentifier | No | â€” | PK,FK Conversations | Conversation Id |
| UserId | uniqueidentifier | No | â€” | PK,FK AspNetUsers | User Id |
| JoinedAtUtc | datetime2(7) | No | UTC | â€” | Joined At Utc |
| LeftAtUtc | datetime2(7) | Yes | â€” | â€” | Left At Utc |

## Messages

Persisted messages; idempotent client send ID.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| ConversationId | uniqueidentifier | No | â€” | FK Conversations,IX,FK member with SenderId | Conversation Id |
| SenderId | uniqueidentifier | No | â€” | FK AspNetUsers | Sender Id |
| ClientMessageId | uniqueidentifier | No | â€” | UQ with SenderId | Client Message Id |
| Body | nvarchar(4000) | No | â€” | â€” | Body |
| CreatedAtUtc | datetime2(7) | No | UTC | â€” | Created At Utc |
| DeletedAtUtc | datetime2(7) | Yes | â€” | â€” | Deleted At Utc |

## MessageReadReceipts

Per-recipient read timestamps.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| MessageId | uniqueidentifier | No | â€” | PK,FK Messages | Message Id |
| UserId | uniqueidentifier | No | â€” | PK,FK AspNetUsers | User Id |
| ReadAtUtc | datetime2(7) | No | UTC | â€” | Read At Utc |

## Stories (implemented in Phase 16)

Twenty-four-hour content lifetime. Reads require an active caller and enforce `ExpiresAtUtc > now` at the exact UTC boundary; owner deletion retains a tombstone while media/view associations are removed transactionally.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| UserId | uniqueidentifier | No | â€” | FK AspNetUsers | User Id |
| CreatedAtUtc | datetime2(7) | No | UTC | â€” | Created At Utc |
| ExpiresAtUtc | datetime2(7) | No | â€” | IX | Expires At Utc |
| DeletedAtUtc | datetime2(7) | Yes | â€” | â€” | Deleted At Utc |

## StoryMedia (implemented in Phase 16)

Story metadata and protected storage.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| StoryId | uniqueidentifier | No | â€” | FK Stories | Story Id |
| AssetId | uniqueidentifier | No | â€” | FK MediaAssets | Asset Id |
| Position | int | No | â€” | UQ with StoryId | Position |
| CreatedAtUtc | datetime2(7) | No | UTC | â€” | Created At Utc |

## StoryViews (implemented in Phase 16)

Distinct viewers; caller cannot impersonate viewer.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| StoryId | uniqueidentifier | No | â€” | PK,FK Stories | Story Id |
| ViewerId | uniqueidentifier | No | â€” | PK,FK AspNetUsers | Viewer Id |
| ViewedAtUtc | datetime2(7) | No | UTC | â€” | Viewed At Utc |

## ReelViews (implemented in Phase 17)

Distinct view event for a reel. The composite key makes repeat view recording idempotent; `ViewedAtUtc` is refreshed for an existing viewer. Suspended or blocked viewers are excluded from aggregate projections.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| PostId | uniqueidentifier | No | â€” | PK,FK Posts,IX | Post Id |
| ViewerId | uniqueidentifier | No | â€” | PK,FK AspNetUsers | Viewer Id |
| ViewedAtUtc | datetime2(7) | No | UTC | â€” | Viewed At Utc |

## Reports

Implemented in Phase 18 by `20261201114143_ReportingModeration`. Confidential report with exactly one typed target. `TargetType` is 1=user, 2=post or 3=comment; `Status` is 0=pending, 1=resolved or 2=dismissed. Pending rows have no `ResolvedAtUtc`; closed rows have one. The API keeps reporter identity and descriptions out of ordinary user responses, and moderator queue/action access is role restricted.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| Id | uniqueidentifier | No | - | PK | Report Id |
| ReporterId | uniqueidentifier | No | - | FK AspNetUsers | Reporter Id |
| TargetType | tinyint | No | - | target enum check | Target Type |
| TargetUserId | uniqueidentifier | Yes | - | FK AspNetUsers,IX | Target User Id |
| TargetPostId | uniqueidentifier | Yes | - | FK Posts,IX | Target Post Id |
| TargetCommentId | uniqueidentifier | Yes | - | FK Comments,IX | Target Comment Id |
| Reason | nvarchar(50) | No | - | nonblank check | Reason |
| Description | nvarchar(1000) | Yes | - | - | Description |
| Status | tinyint | No | 0 pending | status check | Status |
| CreatedAtUtc | datetime2(7) | No | UTC | - | Created At Utc |
| ResolvedAtUtc | datetime2(7) | Yes | - | closed-status check | Resolution time |
| RowVersion | rowversion | No | generated | concurrency | Row Version |

`CK_Reports_TargetType` restricts the target enum; `CK_Reports_TargetMatch` requires exactly one nullable target FK matching it; `CK_Reports_Status` restricts status values; `CK_Reports_ResolvedAt` enforces the pending/closed timestamp invariant; and `CK_Reports_Reason` rejects blank reasons after trimming. `IX_Reports_Status_CreatedAtUtc_Id` supports the protected moderator queue and `IX_Reports_ReporterId_CreatedAtUtc` supports reporter history. Target and reporter foreign keys are NO ACTION.

## ModerationActions

Implemented in Phase 18 by `20261201114143_ReportingModeration`. Reviewer action attached to a report. `ActionType` is 1=dismiss or 2=remove content; actions are append-only evidence for the report decision.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| Id | uniqueidentifier | No | - | PK | Action Id |
| ReportId | uniqueidentifier | No | - | FK Reports | Report Id |
| ModeratorId | uniqueidentifier | No | - | FK AspNetUsers | Moderator Id |
| ActionType | tinyint | No | - | action enum check | Action Type |
| Note | nvarchar(1000) | Yes | - | - | Note |
| CreatedAtUtc | datetime2(7) | No | UTC | - | Created At Utc |

`CK_ModerationActions_ActionType` restricts action values. `IX_ModerationActions_ReportId_CreatedAtUtc` supports action history; the generated schema also adds the moderator lookup index. Report and moderator foreign keys use NO ACTION.

## AuditLogs

Implemented in Phase 18 by `20261201114143_ReportingModeration`. Restricted administrative/security event history. Audit rows carry event metadata only; credentials, tokens and report descriptions are not copied into this table.

| Column | SQL type | Nullable | Default | Key / rule | Description |
|---|---|---|---|---|---|
| Id | uniqueidentifier | No | - | PK | Audit Id |
| ActorId | uniqueidentifier | Yes | - | FK AspNetUsers | Actor Id |
| EventType | nvarchar(80) | No | - | required | Event Type |
| TargetId | uniqueidentifier | Yes | - | - | Target Id |
| TraceId | nvarchar(64) | Yes | - | - | Trace Id |
| CreatedAtUtc | datetime2(7) | No | UTC | - | Created At Utc |

`IX_AuditLogs_CreatedAtUtc_Id` supports newest-first audit review and `IX_AuditLogs_ActorId` supports actor filtering. The optional actor FK uses NO ACTION.
## Incremental schema notes

UserSettings.IsPrivate entered in Phase 7 (implemented); preferences/UI follow in Phase 8. Notifications.MessageId FK and Kind 8 message events are implemented in Phase 15. Avatar assets must be caller-owned, finalized and eligible; nullable AvatarAssetId is filtered unique. ReplacedById is filtered unique for an optional linear chain. Messages uses a composite ConversationId/SenderId FK to retained membership.

## Examples and finalization

Fictional account Mira Vale / mira@example.test, hashtag slowliving normalized to SLOWLIVING, image caption A quiet morning. Actual GUIDs/hashes come from Identity workflows; no automatic account seed exists. The thirteen EF migrations are authoritative; normalized email is required and unique. Reports, moderation actions and audit logs are installed by Phase 18 and are not removed through cascading account deletion. Reply parent must share PostId; message sender must be a conversation member; AuthSessions controls refresh ownership.




