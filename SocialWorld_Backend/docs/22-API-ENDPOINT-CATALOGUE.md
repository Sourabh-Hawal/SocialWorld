# API endpoint catalogue

The catalogue is a staged contract. The registration, login, current-account, CSRF, refresh, logout, password-recovery and email-verification routes marked **Implemented** below are the Phase 5 endpoints. The profile and current-avatar routes marked **Implemented** are the Phase 6 endpoints. The follow, follow-request, and minimal privacy-switch routes marked **Implemented** are the Phase 7 endpoints. The settings and block routes marked **Implemented** are the Phase 8 endpoints. Post and protected post-media routes are implemented in Phase 9; the home feed is implemented in Phase 10. Phase 11 interaction routes, Phase 12 search/hashtag routes, Phase 13 Explore, Phase 14 Notifications, Phase 15 Messaging, Phase 16 Stories, Phase 17 Reels, Phase 18 Reporting and moderation, and Phase 19 Admin below are implemented. Phase 20 hardens the existing contracts without adding routes. Later rows remain proposed until their approved phase is completed. Methods combined in a row are distinct operations, finalized as separate OpenAPI contracts in their module. Status lists are expected examples; 401/403/429/500 follow the shared API rules where applicable. All parameters are validated and every ownership check uses the current principal. Public read behavior is constrained by the content policy. The Phase 20 API surface remains at 63 distinct OpenAPI paths.

| Phase / feature | Method | URL | Authentication / authorization | Request / response | Validation and business behavior | Expected status |
|---|---|---|---|---|---|---|
| 5.3 Auth **(Implemented)** | POST | /api/auth/register | Public | `RegistrationRequest` -> `AccountSummary` | Data-annotation and cross-field validation; normalized username/email uniqueness through Identity; assigns the default User role; no password or token in the response | 201,400,409,500 |
| 5.5 Auth **(Implemented)** | POST | /api/auth/login | Public; CSRF and exact Origin when Origin is sent | `LoginRequest` â†’ `AuthResponse` plus `__Host-sw_refresh` | Confirmed outside Development, non-suspended, non-locked account; five-minute access JWT in the body and hash-only refresh cookie | 200,400,401,403,500 |
| 5.7 Auth **(Implemented)** | GET | /api/auth/csrf | Public exact-origin | None â†’ `CsrfTokenResponse` | Secure double-submit cookie bootstrap; no account disclosure | 200,403 |
| 5.7 Auth **(Implemented)** | POST | /api/auth/refresh | Refresh cookie + CSRF + exact Origin | None â†’ `AuthResponse` | Single-use atomic rotation; family/session revocation on replay; no raw token persistence | 200,401,403 |
| 5.8 Auth **(Implemented)** | POST | /api/auth/logout | Current session JWT + CSRF + exact Origin | None â†’ empty | Revoke session/family atomically and clear refresh/CSRF cookies | 204,401,403 |
| 5.9 Auth **(Implemented)** | POST | /api/auth/forgot-password | Public + exact-origin + rate limit | `EmailRequest` â†’ `PasswordRecoveryAcknowledgement` | Generic 202 for existing and unknown accounts; purpose-bound Identity token is sent through the development sink; message bodies and reset URLs are not logged | 202,400,403,429 |
| 5.9 Auth **(Implemented)** | POST | /api/auth/reset-password | Public + exact-origin + rate limit | `PasswordResetRequest` â†’ empty | Identity token is single-purpose/expiring; successful reset revokes every account session; invalid email/token/password is generic 400 | 204,400,403,429 |
| 5.9 Auth **(Implemented)** | POST | /api/auth/change-password | Owner JWT + exact-origin | `ChangePasswordRequest` â†’ empty | Validates current/new password; successful change revokes every account session | 204,400,401,403 |
| 5.10 Auth **(Implemented)** | POST | /api/auth/send-verification-email | Public + exact-origin + rate limit | `EmailRequest` â†’ `EmailVerificationAcknowledgement` | Generic 202 for known/unknown accounts; sends only to active unconfirmed users | 202,400,403,429 |
| 5.10 Auth **(Implemented)** | POST | /api/auth/verify-email | Public + exact-origin + rate limit | `VerificationRequest` â†’ empty | One-hour Identity confirmation token; first successful confirmation persists `EmailConfirmed`; invalid, suspended, expired and replayed tokens are generic 400 | 204,400,403,429 |
| 5 Auth **(Implemented)** | GET | /api/auth/me | Current session JWT | None â†’ `AccountSummary` | Reads the signed-in account and current database role; does not rotate the refresh cookie | 200,401,500 |
| 6 Profile **(Implemented)** | GET | /api/profiles/{username} | Anonymous | Username â†’ `ProfileView` | Public. Never returns email or secrets. Unknown and suspended accounts are 404. Follower and following counts are real from Phase 7; the post count is 0 until posts exist. Phase 7 adds `isPrivate` and the caller's `relationship` | 200,404 |
| 6 Profile **(Implemented)** | PATCH | /api/profiles/me | Owner JWT + If-Match | `UpdateProfileRequest` â†’ `ProfileView` | Username cannot change. Display name stays on the account. Missing If-Match is 428. A stale or invalid version is 412 | 200,400,401,412,428 |
| 6 Profile **(Implemented)** | POST | /api/profiles/me/avatar | Owner JWT | JPEG or PNG file â†’ `ProfileView` | Magic bytes only. Metadata is stripped. Pixels are not re-encoded. Max 10 MiB | 200,400,401,409,413,415 |
| 6 Profile **(Implemented)** | DELETE | /api/profiles/me/avatar | Owner JWT | None â†’ empty | Removes the current avatar. Already absent is 204. A replacement that wins is 409 | 204,401,409 |
| 6 Media **(Implemented for the current avatar)** | GET | /api/media/{assetId} | Authenticated caller | GUID â†’ bytes | Current finalized avatar of a non-suspended account only. Stale URLs are 404. Range and post or story parents stay later | 200,401,404 |
| 7 Follow **(Implemented)** | PUT | /api/follows/{userId} | Caller JWT | None â†’ `FollowStatusView` | Idempotent. Public target is followed; private target gets one pending request. Self is 400; unknown or suspended target is 404. Blocks arrive in Phase 8 | 200,400,401,404 |
| 7 Follow **(Implemented)** | DELETE | /api/follows/{userId} | Caller JWT | None â†’ empty | Idempotent. Removes the follow and any pending outgoing request. Self is 400; an account that does not exist is 404 | 204,400,401,404 |
| 7 Follow **(Implemented)** | GET | /api/users/{userId}/followers | Anonymous; private lists need owner or approved follower | `cursor`, `limit` 1-50 â†’ `FollowPage<FollowListItem>` | Newest first, keyset cursor, suspended accounts excluded. Hidden, unknown, or suspended owner is 404 | 200,400,404 |
| 7 Follow **(Implemented)** | GET | /api/users/{userId}/following | Anonymous; private lists need owner or approved follower | `cursor`, `limit` 1-50 â†’ `FollowPage<FollowListItem>` | Same rules as followers | 200,400,404 |
| 7 Follow **(Implemented)** | GET | /api/follow-requests | Recipient JWT | `cursor`, `limit` 1-50 â†’ `FollowPage<FollowRequestItem>` | Incoming pending requests only; suspended requesters excluded | 200,400,401 |
| 7 Follow **(Implemented)** | POST | /api/follow-requests/{requestId}/approve | Recipient JWT | None â†’ empty | Conditional delete plus follow insert in one transaction. Not the recipient's, already handled, lost race, or suspended requester is 404. No `If-Match`: the row is pending-only | 204,401,404 |
| 7 Follow **(Implemented)** | DELETE | /api/follow-requests/{requestId} | Recipient JWT | None â†’ empty | Declines the caller's incoming request only. A requester cancels with `DELETE /api/follows/{userId}` | 204,401,404 |
| 7 Privacy switch **(Implemented, minimal)** | PUT/DELETE | /api/settings/me/private | Owner JWT | None â†’ empty | PUT makes the account private; DELETE makes it public and approves pending requests from active accounts. Replaced in the UI by Phase 8 `PATCH /api/settings/me` | 204,401 |
| 8 Privacy **(Implemented)** | GET | /api/settings/me | Owner JWT | None â†’ `SettingsView` + ETag | Creates a public/system row if missing. Version is base64 rowversion | 200,401 |
| 8 Privacy **(Implemented)** | PATCH | /api/settings/me | Owner JWT + If-Match | `UpdateSettingsRequest` â†’ `SettingsView` | Optional `isPrivate` and `theme` (`system`/`light`/`dark`). Missing If-Match is 428; stale is 412. Going public still approves pending requests from active, unblocked accounts | 200,400,401,412,428 |
| 8 Privacy **(Implemented)** | GET | /api/blocks | Owner JWT | `cursor`, `limit` 1-50 â†’ `FollowPage<BlockedAccountItem>` | Owner-only block list; suspended targets excluded | 200,400,401 |
| 8 Privacy **(Implemented)** | PUT | /api/blocks/{userId} | Caller JWT | None â†’ empty | Idempotent. Removes both-direction follows and requests. Self is 400; unknown or suspended is 404 | 204,400,401,404 |
| 8 Privacy **(Implemented)** | DELETE | /api/blocks/{userId} | Caller JWT | None â†’ empty | Idempotent unblock of the caller's own row only. Does not restore follows | 204,400,401,404 |
| 9 Posts **(Implemented)** | POST | /api/posts | Caller JWT | Multipart media/caption/tags Ã¢â€ â€™ PostDto | Stage assets, validate bounds, persist/finalize | 201,400,413,415 |
| 9 Posts **(Implemented)** | GET | /api/posts/{id} | Live content ACL | GUID Ã¢â€ â€™ PostDto | Allowed state/privacy/block | 200,404 |
| 9 Posts **(Implemented)** | GET | /api/users/{id}/posts | Live content ACL | Cursor/limit Ã¢â€ â€™ Page<PostDto> | Bounded visible nonarchived posts | 200,400,404 |
| 9 Posts **(Implemented)** | PATCH | /api/posts/{id} | Owner + If-Match | CaptionRequest Ã¢â€ â€™ PostDto | Caption/tags/location; concurrency | 200,400,404,412 |
| 9 Posts **(Implemented)** | DELETE | /api/posts/{id} | Owner JWT | None Ã¢â€ â€™ empty | Soft delete; media retention policy | 204,404 |
| 9 Posts **(Implemented)** | PUT/DELETE | /api/posts/{id}/archive | Owner JWT | None Ã¢â€ â€™ empty | Archive/restore owned nondeleted post | 204,404,409 |
| 10 Feed **(Implemented)** | GET | /api/feed | Active caller JWT | `cursor`, `limit` 1-50 -> `FollowPage<PostView>` | Own and accepted-followed posts, newest first; live privacy, blocks, archive/delete/suspension checks | 200,400,401 |
| 11 Engage **(Implemented)** | GET | /api/posts/{postId}/engagement | Post ACL; anonymous for public content | `PostEngagement` | Viewer-filtered like/comment counts and isLiked/isSaved flags | 200,404 |
| 11 Engage **(Implemented)** | PUT/DELETE | /api/posts/{postId}/likes/me | Active JWT + writable post ACL | Empty | Idempotent association; archived posts cannot be changed | 204,401,404,409 |
| 11 Engage **(Implemented)** | GET | /api/posts/{postId}/likes | Post ACL | Cursor/limit -> `FollowPage<LikerView>` | Active, unblocked participants; newest first | 200,400,404 |
| 11 Engage **(Implemented)** | GET/POST | /api/posts/{postId}/comments | Post ACL; active JWT to write | Cursor/limit or `{body,parentCommentId}` -> comment page or `CommentView` | 1-2000 characters; one reply level; same-post parent; content-free unavailable parent tombstone | 200,201,400,401,404,409 |
| 11 Engage **(Implemented)** | PATCH/DELETE | /api/comments/{commentId} | Comment author JWT; If-Match to edit | `{body}` -> `CommentView`; DELETE empty | Owner only; edit version conflicts; delete redacts body and preserves replies | 200,204,400,401,404,409,412,428 |
| 11 Engage **(Implemented)** | PUT/DELETE | /api/comments/{commentId}/likes/me | Active JWT + writable post/comment ACL | Empty | Idempotent; unavailable comments are 404 | 204,401,404,409 |
| 11 Engage **(Implemented)** | PUT/DELETE | /api/posts/{postId}/saved/me | Active caller JWT | Empty | PUT requires writable post ACL; DELETE removes only caller save even for unavailable posts | 204,401,404,409 |
| 11 Engage **(Implemented)** | GET | /api/saved | Active owner JWT | Cursor/limit -> `FollowPage<PostView>` | Current caller only, current post ACL, archives excluded | 200,400,401 |
| 12 Search **(Implemented)** | GET | /api/search | Active caller JWT | `q`, `type`, `limit`, `cursor` -> `SearchPage` | Users, visible hashtag prefixes or relevant public posts; normalized literal input, live blocks and suspension checks | 200,400,401,429 |
| 12 Hashtags **(Implemented)** | GET | /api/hashtags/{name}/posts | Active caller JWT + public discovery policy | Normalized name, `limit`, `cursor` -> `FollowPage<PostView>` | Exact canonical tag; public permitted posts only; unknown and inaccessible-only tags return an empty page | 200,400,401,429 |
| 13 Explore **(Implemented)** | GET | /api/explore | Active caller JWT + public discovery policy | `limit`, `cursor` -> `ExplorePage` | Popular public posts by recent likes; first-page trends/suggestions; live privacy | 200,400,401 |
| 14 Alerts **(Implemented)** | GET | /api/notifications | Recipient JWT | `cursor`, `limit` -> `FollowPage<NotificationView>` | Only current recipient; filter inaccessible targets | 200,400,401 |
| 14 Alerts **(Implemented)** | PUT | /api/notifications/{notificationId}/read | Recipient JWT | None -> empty | Owner/recipient only | 204,401,404 |
| 14 Alerts **(Implemented)** | POST | /api/notifications/read-all | Recipient JWT | None -> empty | Atomic mark of eligible unread | 204,401 |
| 14 Alerts **(Implemented)** | GET | /api/notifications/unread-count | Recipient JWT | None -> `UnreadCountView` | Eligible unread only | 200,401 |
| 15 Messaging **(Implemented)** | GET/POST | /api/conversations | JWT + membership/block | Cursor / DirectConversationRequest Ã¢â€ â€™ page / ConversationDto | Canonical pair, membership uniqueness | 200,201,400,409 |
| 15 Messaging **(Implemented)** | GET/POST | /api/conversations/{id}/messages | Active membership + block policy | Cursor / SendMessageRequest Ã¢â€ â€™ page / MessageDto | Bounded history; ClientMessageId de-duplicates retry | 200,201,400,404 |
| 15 Messaging **(Implemented)** | PUT | /api/messages/{id}/read | Recipient membership | None -> empty | Idempotent receipt, caller identity | 204,404 |
| 16 Stories **(Implemented)** | GET | /api/stories | Active caller JWT | `cursor`, `limit` 1-50 -> `FollowPage<StoryDto>` | Active, unexpired stories visible under current privacy/block/suspension policy; protected cursors | 200,400,401 |
| 16 Stories **(Implemented)** | POST | /api/stories | Owner JWT | Multipart `file` (one JPEG/PNG/MP4/WebM, max 50 MiB) -> `StoryDto` | Magic/signature validation, staged/finalized media, expiry exactly 24 hours from server UTC | 201,400,401,413,415 |
| 16 Stories **(Implemented)** | GET | /api/stories/{id} | Active caller JWT + story ACL | GUID -> `StoryDto` | Exact UTC expiry boundary, privacy/block/suspension rechecked | 200,401,404 |
| 16 Stories **(Implemented)** | DELETE | /api/stories/{id} | Owner JWT | GUID -> empty | Owner-only deletion; media references and local file are cleaned after commit | 204,401,404 |
| 16 Stories **(Implemented)** | PUT | /api/stories/{id}/views/me | Viewer JWT + story ACL | None -> empty | Distinct actual viewer derived from `sub`; repeat view updates timestamp | 204,401,404 |
| 16 Stories **(Implemented)** | GET | /api/stories/{id}/viewers | Owner JWT | `cursor`, `limit` 1-50 -> `FollowPage<StoryViewerDto>` | Owner-only viewer details, protected cursor, suspended viewers excluded | 200,400,401,404 |
| 17 Reels **(Implemented)** | GET/POST | /api/reels | Visibility / owner upload | Cursor / multipart → page / PostDto | Kind=Reel, approved MP4/WebM container, duration 1-60s, max 50 MiB; reuse reactions | 200,201,400,401,413,415 |
| 17 Reels **(Implemented)** | GET | /api/reels/{id} | Content ACL | GUID → PostDto | Require Reel kind; private media policy | 200,401,404 |
| 17 Reels **(Implemented)** | POST | /api/reels/{id}/views | Content ACL | None → empty | Distinct `(PostId,ViewerId)` view recording; current ACL on every request | 204,401,404 |
| 18 Reports **(Implemented)** | POST | /api/reports | Caller JWT + visible target | `CreateReportRequest` → `ReportReceipt` | Exactly one allowed typed target; reason is trimmed and bounded to 50 characters, description is optional and bounded to 1000; one pending report per reporter/target | 201,400,404,409,429 |
| 18 Reports **(Implemented)** | GET | /api/moderation/reports | Moderator/Admin policy | `status`, protected `cursor`, `limit` 1-50 → `ReportPage` | Confidential newest-first queue; reporter identity, target id, reason and description are visible only to Moderator/Admin | 200,400,401,403 |
| 18 Reports **(Implemented)** | POST | /api/moderation/reports/{id}/actions | Moderator/Admin + `If-Match` | `ModerationActionRequest` → `ModerationActionView` | Dismiss or remove post/comment content; user removal is rejected in Phase 18; rowversion, audit and content state update atomically | 200,400,401,403,404,409,412,428 |
| 19 Admin **(Implemented)** | GET | /api/admin/statistics | AdminOnly policy | None → `AdminStatisticsDto` | Bounded aggregate user/post/report counts; active Admin required | 200,401,403 |
| 19 Admin **(Implemented)** | GET | /api/admin/users | AdminOnly policy | `q` ≤80, protected `cursor`, `limit` 1-50 → `AdminUserPage` | Newest-first bounded account search; returns safe identity/role/status fields only; cursor is bound to Admin/query/limit | 200,400,401,403 |
| 19 Admin **(Implemented)** | PUT | /api/admin/users/{id}/suspension | AdminOnly policy | `SuspendUserRequest` reason 1-500 → empty | Suspends account, revokes active sessions/refresh tokens and writes an audit event; self and last active Admin are protected | 204,400,401,403,404,409 |
| 19 Admin **(Implemented)** | DELETE | /api/admin/users/{id}/suspension | AdminOnly policy | None → empty | Reactivates a suspended account and writes an audit event; self/unknown targets follow the same administrative policy | 204,401,403,404,409 |
| 3 Foundation | GET | /health/live; /health/ready | Minimal public health | None Ã¢â€ â€™ safe health status | Ready reflects actual SQL availability; no secrets | 200,503 |
| 14 Realtime **(Implemented)** / 15 Messaging **(Implemented)** | SignalR | /hubs/notifications; /hubs/messages | Active session, recipient/member | Event DTOs | Both hubs use JWT authorization; SQL persistence precedes best-effort delivery and reconnect reads authoritative history | Authorized connection or denial |

## Phase 15 implemented contract

Sources: src/SocialWorld.Api/Messaging/MessagingController.cs, MessagingService.cs, MessagingContracts.cs, MessagingPaging.cs and MessagesHub.cs.

- POST /api/conversations accepts {userId} and creates or returns the canonical one-to-one conversation for the unordered caller/target pair. Self, unknown, suspended and either-direction blocked targets are rejected without disclosing unavailable accounts. GET /api/conversations returns the caller's active memberships ordered by latest activity.
- GET /api/conversations/{conversationId}/messages returns newest-first {items,nextCursor,hasMore} history. Both conversation and caller are bound into the protected cursor; default limit is 20 and maximum is 50. Cursor reuse with another viewer, conversation or limit is a safe 400.
- POST /api/conversations/{conversationId}/messages accepts clientMessageId (non-empty GUID) and plain-text body (1-4000 UTF-16 code units after trim). Active membership, suspension and both block directions are checked. A repeated sender/client/conversation retry returns the existing message without a duplicate row.
- PUT /api/messages/{messageId}/read is membership-scoped and idempotent. The conversation projection reports unread count; history marks a message read for the current viewer. Message reads never accept a client-supplied user id.
- MessagesHub is exposed at /hubs/messages and requires a JWT. It adds the authenticated account to a server-owned group; message events are best-effort after the SQL transaction. Reconnects read SQL conversation history and unread state rather than trusting a transient event.
- Message notifications use Notification Kind Message=8, persist Notifications.MessageId in the send transaction and retain recipient/block/suspension filtering. MessageView contains sender identity, client id, body, timestamps and read/deleted state; no credentials or storage keys are returned.
- The additive migrations are 20261123115144_DirectMessaging and 20261126063136_Stories. Stories add protected image/video media and viewer policy without resetting existing data. OpenAPI contains 54 paths after Phase 16.
## Phase 19 implemented contract

Sources: `src/SocialWorld.Api/Admin/AdminController.cs`, `AdminService.cs`, `AdminContracts.cs`, `AdminPaging.cs` and `src/SocialWorld.Infrastructure/Persistence/Moderation/ModerationEntities.cs`.

- `GET /api/admin/statistics` requires an active Admin principal and returns bounded aggregate counts for total, active and suspended users, posts, total reports and pending reports. Moderator and ordinary-user tokens receive 403 through the `AdminOnly` policy.
- `GET /api/admin/users` requires Admin and accepts an optional search term up to 80 characters, a protected cursor and a limit from 1 to 50. Newest-first pages expose only safe identity, role, creation and suspension fields; the cursor is bound to administrator, canonical query and limit.
- `PUT /api/admin/users/{id}/suspension` validates a trimmed 1-500 character reason, protects the calling account and the last active Admin, sets `IsSuspended`, revokes active AuthSessions and RefreshTokens, and records `AdminUserSuspended` in `AuditLogs` atomically.
- `DELETE /api/admin/users/{id}/suspension` reactivates a target and records `AdminUserReactivated`; all mutations require the current Admin policy and derive actor identity from the bearer subject. No schema migration was needed for Phase 19; the existing audit/session model is reused. OpenAPI contains 63 paths after Phase 19.

## Phase 18 implemented contract

Sources: `src/SocialWorld.Api/Moderation/ReportsController.cs`, `ReportService.cs`, `ModerationContracts.cs`, `ReportPaging.cs` and `src/SocialWorld.Infrastructure/Persistence/Moderation/ModerationEntities.cs`.

- `POST /api/reports` requires an active bearer account and accepts exactly one target: `targetType` User (1), Post (2) or Comment (3), with the matching target id. The target must be visible under the live privacy, block, suspension and deleted-content policy. `reason` is required after trimming and is limited to 50 characters; `description` is optional and limited to 1000 characters. A second pending report by the same reporter for the same target returns 409.
- `GET /api/moderation/reports` requires the Moderator or Admin role. It returns a protected, newest-first keyset page filtered by Pending, Resolved or Dismissed status. The response is confidential: ordinary users cannot access the queue, and report details are never exposed through public content projections.
- `POST /api/moderation/reports/{id}/actions` requires Moderator/Admin, an `If-Match` report version and a Dismiss or RemoveContent action. The service locks the pending report, verifies the version, updates post/comment deletion state when requested, closes the report, records a ModerationAction and writes an AuditLog in one transaction. User-target content removal remains unavailable; Phase 19 provides a separate Admin account-suspension policy.
- Reports enforce typed target/status/resolution checks, reason bounds and no-cascade foreign keys. `AuditLogs` retain event type, optional actor/target and trace id without exposing reporter secrets. The additive migration is `20261201114143_ReportingModeration`; OpenAPI contains 60 paths after Phase 18.

## Phase 17 implemented contract

Sources: `src/SocialWorld.Api/Reels/ReelsController.cs`, `ReelService.cs`, `ReelContracts.cs`, `src/SocialWorld.Infrastructure/Persistence/Reels/ReelView.cs` and `Profiles/MediaController.cs`.

- `POST /api/reels` accepts one multipart MP4 or WebM video, up to 50 MiB. The server validates the container signature and bounded duration metadata (1-60 seconds), stages and finalizes the original under the protected posts key, and returns a `PostView` whose `kind` is `reel`, media includes `durationSeconds`, and engagement is the shared post projection.
- `GET /api/reels` and `GET /api/reels/{id}` use the current active/private/follow/block/suspension content policy. The list uses newest-first timestamp/GUID keyset paging with limits 1-50.
- `POST /api/reels/{id}/views` derives the viewer from the bearer `sub` claim and inserts one `ReelViews` row under a serializable guarded write. Repeats are idempotent; inaccessible or non-reel IDs return 404.
- `GET /api/media/{assetId}` now enables authenticated byte-range processing for finalized reel files while resolving the live ACL before opening the local stream. Frontend playback fetches protected bytes with the in-memory token and revokes object URLs on unmount.
- Existing `/api/posts/{id}/likes`, `/saved`, `/comments` and `/engagement` routes accept reels because they operate on the shared Post row and content policy.

The Phase 17 focused SQL/API/browser gates are pending repair of the LocalDB automatic instance; unit media-boundary checks and frontend TypeScript/build checks pass.

## Phase 16 implemented contract

Sources: `src/SocialWorld.Api/Stories/StoriesController.cs`, `StoryService.cs`, `StoryContracts.cs` and `StoryPaging.cs`.

- `POST /api/stories` accepts one multipart `file`, bounded by `Media:MaxStoryBytes` (50 MiB by default). JPEG/PNG bytes pass the existing sanitizer; MP4/WebM uploads require the supported container signatures. The server stages a generated `stories/{owner}/{asset}` key, persists the story and media metadata, finalizes the file, and returns `Created` only after projection succeeds.
- `GET /api/stories` and `GET /api/stories/{id}` require an active bearer subject. The list cursor is protected and bound to `stories`, viewer and limit. Rows with `DeletedAtUtc` set or `ExpiresAtUtc <= now` are hidden, private owners require an accepted follow, and both block directions and suspension deny access.
- `DELETE /api/stories/{id}` derives ownership from `sub`, removes views/media references in a transaction and deletes local files after commit. `PUT /api/stories/{id}/views/me` derives the viewer from `sub`, updates the timestamp on repeat and uses `(StoryId, ViewerId)` for distinctness. `GET /api/stories/{id}/viewers` is owner-only and excludes suspended or currently blocked viewers.
- Story `Media` entries expose only asset id, kind, content type, bounded metadata and `/api/media/{assetId}`. That media route rechecks the story ACL at request time and never exposes a storage key or public static path. The frontend uses authenticated blob fetches and revokes object URLs.

## Proposed examples

Registration request (all data fictional):

```json
{"username":"mira_vale","email":"mira@example.test","displayName":"Mira Vale","password":"<user supplied>","confirmPassword":"<same user supplied>"}
```

201 response is an AccountSummary containing id/username/email/displayName, verification status and role, never password/hash/refresh token. Login returns `AuthResponse` with `accessToken` and `expiresAtUtc`, and keeps the refresh credential in Set-Cookie. `GET /api/auth/me` returns the current AccountSummary. A GET feed response is {items:[PostDto],nextCursor:null,hasMore:false}. Private inaccessible resources return 404 without disclosing existence. Validation returns field errors and traceId as shown in [API design](08-API-DESIGN.md).

Each module must expand its entries with real request/response DTO fields, sample requests/responses, parameter constraints, exact errors/statuses, implemented class paths and generated OpenAPI evidence before it is marked complete. The catalogue is deliberately staged rather than a claim that dozens of dummy endpoints work. Phase 5 implements registration, credential validation/lockout, JWT/session/refresh/CSRF behavior, logout/revocation, password recovery/change, email verification/resend, and the current-account read. Phase 6 implements the profile and current-avatar routes below. There is no `GET /api/profiles/me`. Account workflows that belong to later phases remain proposed. The generated OpenAPI document lists 17 paths.

## Phase 5.3 implemented contract

Source: `src/SocialWorld.Api/Accounts/AuthController.cs` and `src/SocialWorld.Api/Accounts/RegistrationModels.cs`.

- Request fields: `displayName` (2â€“80 characters), `username` (3â€“30 ASCII letters, numbers or underscore), `email` (valid address, maximum 256 characters), `password` and `confirmPassword` (12â€“128 characters and equal).
- `201 Created`: returns `AccountSummary` with `id`, `username`, `email`, `displayName`, `emailConfirmed` (`false`) and `role` (`User`). Passwords, hashes and tokens are never returned.
- `400 Bad Request`: returns field validation errors and a trace identifier; no account is written for invalid input.
- `409 Conflict`: returned when normalized username or email already exists.
- `500 Internal Server Error`: returned if default-role assignment cannot be completed; the newly created account is cleaned up when possible.

## Phase 5.5 implemented contract

Source: `src/SocialWorld.Api/Accounts/AuthController.cs` and `src/SocialWorld.Api/Accounts/LoginModels.cs`.

- Request fields: `email` (valid address, maximum 256 characters) and `password` (12â€“128 characters, with a lowercase letter, an uppercase letter, a digit, and a non-alphanumeric character).
- `200 OK`: returns `AuthResponse` with `accessToken`, `expiresAtUtc`, and `account` (`id`, `username`, `email`, `displayName`, `emailConfirmed`, and `role`). The refresh credential is returned only in the `__Host-sw_refresh` cookie. The JSON body does not contain the refresh token or session id.
- `400 Bad Request`: returns validation errors for missing, malformed or out-of-range fields.
- `401 Unauthorized`: one generic ProblemDetails contract covers unknown email, wrong password, unconfirmed account, suspended account and active lockout; account existence and lockout timing are not disclosed.
- `500 Internal Server Error`: sanitized response for an unexpected Identity state update failure.

## Phase 5.7 implemented contract

Source: `src/SocialWorld.Api/Accounts/AuthenticationTokenService.cs`, `src/SocialWorld.Api/Accounts/AuthController.cs` and `src/SocialWorld.Api/Accounts/TokenModels.cs`.

- `GET /api/auth/csrf` returns `{token}` and sets a Secure, SameSite=Strict, non-HttpOnly `__Host-sw_csrf` cookie.
- `POST /api/auth/refresh` requires the `__Host-sw_refresh` cookie, matching `X-CSRF-Token` and an exact configured Origin when supplied. It returns `AuthResponse` with a five-minute access JWT and replaces the refresh cookie.
- Refresh credentials are random 32-byte values returned only in the HttpOnly `__Host-sw_refresh` cookie; SQL stores only SHA-256 hashes. A consumed-token replay revokes the session and refresh family.
- JWTs carry `sub`, `sid`, `jti` and role claims. When `sid` is present, bearer validation checks the live session, revocation, absolute expiry, suspension, and that the token role is still one of the user's current roles. `GET /api/auth/me` returns that current account and does not rotate the refresh cookie.

## Phase 5.8 implemented contract

Source: `src/SocialWorld.Api/Accounts/AuthController.cs` and `src/SocialWorld.Api/Accounts/AuthenticationTokenService.cs`.

- `POST /api/auth/logout` requires a valid bearer access token containing `sid`, the matching CSRF cookie/header pair and an exact configured Origin when supplied.
- `204 No Content`: revokes the current session and all refresh tokens, then expires both `__Host-sw_refresh` and `__Host-sw_csrf`.
- `401 Unauthorized`: returned when the bearer session is missing or invalid. `403 Forbidden` is returned for invalid Origin/CSRF state.

## Phase 5.9 implemented contract

Source: `src/SocialWorld.Api/Accounts/AuthController.cs`, `src/SocialWorld.Api/Accounts/PasswordModels.cs`, `src/SocialWorld.Api/Accounts/AuthenticationTokenService.cs` and `src/SocialWorld.Infrastructure/Email/DevelopmentEmailSink.cs`.

- `POST /api/auth/forgot-password` accepts `email` (valid address, maximum 256 characters) and returns `202 Accepted` with the same generic `message` for known, unknown and suspended accounts. Existing active accounts receive a one-hour Identity password-reset token through the development sink, whose default root is `%TEMP%\\SocialWorld\\mail`.
- `POST /api/auth/reset-password` accepts `email` or `userId`, the purpose-bound `token`, and 
ewPassword`/`confirmPassword` (12â€“128 characters and equal). It returns `204 No Content` only after Identity consumes the token and revokes all sessions; invalid or expired tokens return a generic `400`.
- `POST /api/auth/change-password` requires the current bearer session and accepts `currentPassword`, 
ewPassword` and `confirmPassword` (12â€“128 characters and equal). It returns `204 No Content` after Identity validates the current password and revokes all sessions; invalid credentials/passwords return generic `400`/`401` responses.
- The development sink stores JSON mail artifacts outside the repository and served frontend tree, keeps a process-local test view, and never logs message bodies or reset URLs. The React forgot, reset, and change-password screens call these endpoints. Mail files use PascalCase property names.

Example requests:

```json
{"email":"mira@example.test"}
```

```json
{"email":"mira@example.test","token":"<mail-token>","newPassword":"<new password>","confirmPassword":"<same new password>"}
```

```json
{"currentPassword":"<current password>","newPassword":"<new password>","confirmPassword":"<same new password>"}
```

## Phase 5.10 implemented contract

Source: `src/SocialWorld.Api/Accounts/AuthController.cs`, `src/SocialWorld.Api/Accounts/VerificationModels.cs` and `src/SocialWorld.Infrastructure/Email/DevelopmentEmailSink.cs`.

- Registration now generates a one-hour Identity email-confirmation token and sends a verification URL through the development sink. Delivery failures are logged without message bodies, URLs or token values; resend remains available through the generic endpoint.
- `POST /api/auth/send-verification-email` accepts a validated email and returns the same `202` acknowledgement for known, unknown, confirmed and suspended accounts. Only active unconfirmed accounts receive a new verification message.
- `POST /api/auth/verify-email` accepts `email` or `userId` plus the token. The first valid request returns `204 No Content` and persists `EmailConfirmed`; unknown, suspended, malformed, invalid, expired and replayed requests return generic `400` responses.
- Existing Identity lockout remains authoritative: five failed password attempts trigger the configured 15-minute lockout, and login continues to return a generic `401` while the account is locked or unconfirmed.
- Confirmed email is required outside Development; Development retains the verification flow without blocking local sign-in.

Example requests:

```json
{"email":"mira@example.test"}
```

```json
{"email":"mira@example.test","token":"<verification-token>"}
```

## Phase 6 implemented contract

Source: `src/SocialWorld.Api/Profiles/ProfilesController.cs`, `src/SocialWorld.Api/Profiles/MediaController.cs`, `src/SocialWorld.Api/Profiles/UserProfileService.cs`, and `src/SocialWorld.Application/Media/AvatarImageSanitizer.cs`.

- `GET /api/profiles/{username}` is anonymous. The username is 3-30 ASCII letters, digits, or underscores and is matched to the normalized account name. The response is `ProfileView`: user id, username, display name, bio, website, location, joined date from `CreatedAtUtc`, post/follower/following counts, avatar URL, and the base64 rowversion when a profile row exists. Email, password hash, and other secrets are not returned. An unknown or suspended account is 404. Counts were 0 in Phase 6; Phase 7 made the follower and following counts real.
- A public read of an account that has no profile row returns 200 with a null version and does not insert a row. The signed-in owner reading their own username creates the empty row so the edit form has a version.
- `PATCH /api/profiles/me` requires the owner bearer token and `If-Match`. A missing or blank version, including `*`, is 428. A present value that is not a valid 8-byte version is 412. A stale rowversion is 412. The response version is also in the JSON body. The response sets a quoted `ETag`. Username changes are ignored. Display name stays on `AspNetUsers` and must be 2-80 characters. Bio is at most 500 characters, location at most 100, and website must be an absolute `https` URL with no credentials. An empty website is stored as null.
- `POST /api/profiles/me/avatar` accepts one JPEG or PNG, identified by magic bytes. SVG and HTML are rejected. The sanitizer strips JPEG `APP` and `COM` segments and PNG ancillary chunks, keeping `IHDR`, `PLTE`, `IDAT`, `IEND`, and `tRNS`, and checks CRC32. It does not re-encode pixels, so a JPEG orientation tag is removed as metadata and the pixels are not rotated. An edge above 4096 pixels, or more than 8,000,000 pixels, is rejected. The configured maximum is 10 MiB. The stored key is server-generated. Replacement is conditional: the loser of a concurrent replace receives 409 and its new file is deleted.
- `DELETE /api/profiles/me/avatar` returns 204 when the avatar is removed or was already absent. A concurrent replacement that wins returns 409.
- `GET /api/media/{assetId}` requires a bearer token and returns bytes only when that asset is the current finalized avatar of a non-suspended account. The disposition is inline and does not echo a user filename. After removal or replacement, the previous URL is 404. Range requests and post or story parents are not implemented.

## Phase 7 implemented contract

Source: `src/SocialWorld.Api/Follows/FollowsController.cs`, `src/SocialWorld.Api/Follows/SettingsController.cs`, `src/SocialWorld.Api/Follows/FollowService.cs`, and `src/SocialWorld.Api/Follows/FollowPaging.cs`. OpenAPI lists 24 paths.

- `ProfileView` gains `isPrivate` and `relationship`. The relationship is `self`, `following`, `requested`, or 
one` for a signed-in caller and null for an anonymous one. `followerCount` and `followingCount` count only non-suspended accounts.
- `PUT /api/follows/{userId}` returns `FollowStatusView` `{ userId, status }` with status `following` or `requested`. A public target is followed, and any pending request from the caller is deleted in the same transaction. A private target gets one request. Repeating the call, or losing a concurrent race on the primary key or unique index, still returns 200 with the same status. Following yourself is 400. An unknown or suspended target is 404.
- `DELETE /api/follows/{userId}` returns 204 whether or not a follow or request existed. It removes the follow and any pending outgoing request in one transaction. Self is 400. An account id that does not exist is 404.
- `GET /api/users/{userId}/followers` and `/following` are anonymous. `limit` defaults to 20 and must be 1-50. `cursor` is an opaque base64url value of 24 bytes (timestamp ticks and the other account id); a malformed cursor or limit is 400 ValidationProblemDetails. The response is `{ items, nextCursor, hasMore }`, and each item is `{ userId, username, displayName, followedAtUtc }`. Order is newest first, with the other account id as the tie-breaker. Suspended accounts are excluded. A suspended or unknown owner is 404. A private owner's lists are 404 to anyone except the owner and approved followers.
- `GET /api/follow-requests` returns the caller's incoming pending requests as `{ id, userId, username, displayName, requestedAtUtc }` with the same paging rules. Requests from suspended accounts are not listed.
- `POST /api/follow-requests/{requestId}/approve` deletes the request only when its target is the caller and then inserts the follow with `WHERE NOT EXISTS`, in one read-committed transaction. The response is 204. A request that is not addressed to the caller, was already handled, lost a concurrent approval, or comes from a suspended account is 404. Because the row exists only while pending, there is no version or `If-Match`; this replaces the proposed 409 and 412 responses.
- `DELETE /api/follow-requests/{requestId}` declines an incoming request with a conditional delete: 204 or 404. The requester cancels through `DELETE /api/follows/{userId}`.
- `PUT /api/settings/me/private` and `DELETE /api/settings/me/private` return 204. The update-or-insert runs with `UPDLOCK, SERIALIZABLE`, so concurrent calls leave one `UserSettings` row. Going public also turns pending requests from active accounts into follows and deletes every pending request for that account in the same transaction. This is the minimal Phase 7 control; Phase 8 adds `GET`/`PATCH /api/settings/me` and the settings screen while keeping these routes.
- Not in Phase 7: blocks, follow suggestions, username search, and follow notifications.

## Phase 8 implemented contract

Source: `src/SocialWorld.Api/Privacy/SettingsController.cs`, `BlocksController.cs`, `SettingsService.cs`, `BlockService.cs`, and the follow/profile integrations. OpenAPI lists 27 paths.

- `GET /api/settings/me` returns `SettingsView` `{ isPrivate, theme, version }` and a quoted ETag. A missing row is created as public with theme `system`.
- `PATCH /api/settings/me` requires `If-Match`. Body fields are optional `isPrivate` and `theme` (`system`, `light`, `dark`). An empty body is 400. Missing If-Match is 428; stale version is 412. Going public still approves pending requests, and skips pairs that are blocked in either direction.
- `PUT /api/settings/me/private` and `DELETE /api/settings/me/private` remain for the Phase 7 switch.
- `PUT /api/blocks/{userId}` is idempotent. It inserts the block, then deletes both-direction follows and requests in one transaction. Self is 400. Unknown or suspended is 404. Unblocking never restores those rows.
- `DELETE /api/blocks/{userId}` removes only the caller's own block row.
- `GET /api/blocks` pages the owner's blocks as `{ userId, username, displayName, blockedAtUtc }` with the same cursor rules as follow lists.
- Profile reads: if the target blocked the viewer the profile is 404; if the viewer blocked the target, `relationship` is `blocked`, `isRestricted` is true, and bio, counts, avatar, and version are withheld. Avatars deny either-direction blocks. Following an account you blocked is 409; following an account that blocked you is 404.
- Concurrent follow and block writers lock block pairs in GUID order and retry deadlocks; an exhausted deadlock is resolved from the current relationship state instead of returning 500.
- Not in Phase 8: posts, hub delivery, notification preferences, or username search.


## Phase 10 home feed contract

`GET /api/feed` requires the signed-in account. It accepts only `cursor` and `limit`; the caller identity determines whose feed is read. `limit` defaults to 20 and accepts 1-50. A successful response is `{ items: PostView[], nextCursor: string | null, hasMore: boolean }`. It reuses the Phase 9 post fields, ordered media and protected `/api/media/{assetId}` URLs. Storage keys, account email and credentials are absent.

Posts are ordered by `CreatedAtUtc DESC, Id DESC` using SQL Server GUID ordering. The keyset predicate and `TOP(limit + 1)` run in SQL after visibility filtering. The extra row determines `hasMore`; the cursor identifies the last returned row. An empty or final page returns 
extCursor: null` and `hasMore: false`.

The versioned ASP.NET Core Data Protection cursor is opaque and authenticated. Its payload contains the UTC timestamp, post ID, caller ID and page size. Continue with the same `limit`. Empty, malformed, oversized, altered, cross-account and wrong-limit cursors return 400 ValidationProblemDetails; restart without a cursor. Cursors from follow lists or profile galleries are not interchangeable with feed cursors.

Only the caller's and accepted-followed authors' active posts appear. Pending requests do not grant visibility. Private followed accounts are included only while the accepted follow remains. Both block directions, suspended authors, deleted posts and archived posts (including the caller's) are excluded before paging. Tagged accounts that are suspended or blocked are omitted. Media metadata includes finalized assets only, and media downloads recheck current ACLs.

Every request rechecks current relationships and content state. New posts above the cursor appear after refresh. Responses are not a snapshot across multiple page requests, and permission changes after a response do not retract already downloaded content. The frontend refreshes on focus, remount and explicit refresh. Existing no-store headers and the shared rate limiter apply. OpenAPI contains 32 paths including this authenticated GET.

## Phase 11 interaction contract

All writes derive ownership from the bearer principal. Create/edit comment bodies are trimmed plain text with a limit of 2000 UTF-16 code units. A reply must target an available top-level comment on the same post. SQL enforces same-post parents with `(ParentCommentId, PostId) -> (Id, PostId)`; the one-level limit is API policy. POST returns the created comment and ETag. PATCH requires that version in `If-Match`: missing is 428, malformed/stale is 412, and another author's or unavailable comment is 404. The post owner does not receive moderation privileges over other authors' comments.

`CommentView` contains `id, postId, userId, username, displayName, parentCommentId, body, createdAtUtc, updatedAtUtc, version, isDeleted, likeCount, isLiked`. A deleted or hidden parent remains only if it anchors a visible reply; its identity, body and version become null, `isDeleted` is true, and its reaction state is suppressed. Deleting a comment clears its stored Body. Deleted leaf comments disappear from lists and active counts.

Likes, comments and saved pages use `limit` 1-50, default 20, with descending UTC timestamp and SQL Server GUID ties. Cursors are opaque, protected and bound to endpoint collection, resource/post, viewer and limit. Malformed or cross-context cursors are 400. Limits count returned rows, including parent tombstones. New comments appear after restarting the first page; cursor pages are not a snapshot. Saved ordering uses save time and PostId, rather than post creation time.

All reads recheck post privacy, accepted follows, both block directions, author suspension and deletion/archive state. Archived owners can read existing discussion, but interactions cannot be changed until restoration. Participant suspension/blocks filter counts and lists consistently. Saved lists include only the caller's currently visible non-archived posts; no other owner's saved-list route exists. Unsave is idempotent even after content becomes unavailable and never discloses post existence.

Mutations hold ACL reads in a serializable transaction. Guarded association inserts and composite primary keys enforce duplicate protection. Comment update locks serialize edit/delete/like changes before conditional rowversion updates. Known rolled-back deadlocks are retried; exhausted contention returns 409. Connection/ambiguous commit errors are not replayed. Feed/detail/saved `PostView` includes an `engagement` object with `likeCount, commentCount, isLiked, isSaved`; feed projections retain their constant five service-query count. At the Phase 11 checkpoint, OpenAPI had 40 paths.

## Phase 12 search and hashtag contract

Sources: `src/SocialWorld.Api/Search/SearchController.cs`, `SearchRules.cs`, `SearchPaging.cs`, `SearchService.cs`, `SearchContracts.cs`, and `src/SocialWorld.Application/Posts/HashtagRules.cs`. These two GET routes bring the implemented API surface to 42 distinct OpenAPI paths. Implementation status does not replace the phase's verification/sign-off record.

Both routes require a bearer token whose subject identifies an existing, non-suspended account. An anonymous, missing-account or suspended caller receives `401`. Ownership and viewer filtering use the authenticated subject. Responses retain the shared `Cache-Control: no-store`, correlation/trace identifiers and rate limiter; rate limiting returns `429` with `Retry-After` when available. Bad query, route-name, limit or cursor input returns field-level `400 ValidationProblemDetails`.

`GET /api/search` accepts required `q` and optional `type=users|hashtags|posts`; omitted type selects `users`. Type names are trimmed and compared case-insensitively. Query normalization applies Unicode NFKC, trims the ends, removes one optional leading `@` for users or `#` for hashtags/posts, and collapses whitespace runs to one space. The normalized query and its invariant-uppercase canonical key must each contain 2-80 UTF-16 code units. Raw input above 512 code units, malformed UTF-16, and remaining Unicode control or format characters are rejected. Compatibility-equivalent input and differences in case share the same cursor context. The response `query` contains normalized display text; its uppercase key is internal.

Search returns this shape, with only the selected result array populated:

```json
{
  "type": "users",
  "query": "mira",
  "users": [
    {
      "userId": "11111111-1111-4111-8111-111111111111",
      "username": "mira_vale",
      "displayName": "Mira Vale",
      "avatarUrl": null,
      "isPrivate": false
    }
  ],
  "hashtags": [],
  "posts": [],
  "nextCursor": null,
  "hasMore": false
}
```

- `users` matches a normalized username prefix or a case-insensitive display-name substring. Each `SearchUserView` has exactly `userId`, `username`, `displayName`, `avatarUrl` and `isPrivate`. Basic identities of private accounts are discoverable; their avatar URL is withheld in this response. Public avatar URLs refer only to current finalized assets and remain protected `/api/media/{assetId}` URLs. Email, profile biography, website, credentials, storage keys and profile versions are absent. Suspended accounts and accounts blocked in either direction are excluded.
- `hashtags` matches a canonical normalized-name prefix. Each `HashtagView` contains 
ame` and `postCount`. A tag appears only when at least one currently permitted public post uses it. Its count uses exactly that same public-content filter, so inaccessible posts never contribute.
- `posts` matches a case-insensitive caption substring or a canonical hashtag-name prefix. It returns the existing `PostView` shape, including finalized media metadata, permitted user tags and viewer-filtered engagement. Text such as `%`, `_` and `[` is literal search input. Parameterized EF queries handle substring/prefix matching; callers cannot supply SQL patterns or raw SQL. Results are newest first, rather than a popularity or full-text relevance ranking.

Post discovery is stricter than following-feed or direct-post access. Every search/tag-page query excludes private-account posts, including the caller's own private posts and posts of accepted private follows. Deleted or archived posts (including the caller's), suspended authors and either-direction blocks are excluded before pagination and counts. Public means absence of a private setting, including accounts that have no settings row. The caption/tag OR condition is evaluated within this public-content filter. Current author, relationship and content policy are checked again on each page; media downloads retain their own live access check.

`GET /api/hashtags/{name}/posts` matches one exact canonical hashtag identity and returns `{ items: PostView[], nextCursor, hasMore }`. A well-formed unknown tag and a tag used only by inaccessible content both return `200` with `items: []`, 
extCursor: null` and `hasMore: false`; existence is not distinguished with `404`.

Hashtag normalization is shared across explicit post tag lists, extracted caption tags and this route. It applies NFKC, removes one optional leading hash after normalization, then uses invariant uppercase for identity. The display name and canonical key each have a maximum of 100 UTF-16 code units, with at least one character. A token starts with a Unicode letter, number or underscore; subsequent characters may also be combining marks. Spaces, punctuation, emoji and malformed UTF-16 are rejected. The canonical SQL column uses `Latin1_General_100_BIN2`, so uniqueness agrees with the application's ordinal canonical-key comparison. This is invariant uppercasing, not a promise to merge every linguistically similar Unicode spelling.

Caption parsing recognizes an ASCII `#` at a token boundary, consumes Unicode letters/numbers/underscores/combining marks, and then normalizes the extracted candidate. Explicit and caption tags are deduplicated by their canonical identity; their combined distinct count may not exceed 30. Existing post creation/edit routes now use this parser. An edit replaces caption and tag associations atomically under the existing `If-Match` contract; a stale edit cannot partially replace tags. These changes do not add a separate association-write endpoint.

Both search and hashtag-post pages accept `limit` 1-50, default 20. Queries apply `TOP(limit + 1)` and keyset predicates in SQL, ordered by the result entity's `CreatedAtUtc DESC, Id DESC` with SQL Server GUID ordering for ties. User/tag ordering uses account/tag creation time; post ordering uses post creation time. The lookahead row determines `hasMore`, and the next cursor identifies the last returned row. Final and empty pages have a null cursor. No total-results count or offset parameter is exposed.

Cursors are opaque, authenticated ASP.NET Core Data Protection values. Their context binds the route collection, canonical query or exact tag, selected search type, authenticated viewer and page size. Empty, oversized (above 512 characters), malformed, altered, wrong-query, cross-type, cross-route, cross-tag, cross-account and wrong-limit cursors return `400`. A compatibility-equivalent/case-equivalent normalized query or tag can continue the same page sequence. Restart without a cursor after changing search context. These cursors cannot be reused as feed, saved, follow or profile-gallery cursors.

SQL Server executes all filtering, ordering, limits and aggregate counts. User/tag search uses two service reads (active viewer and bounded result query); nonempty post search and hashtag pages reuse the four batched post-projection reads plus the active-viewer read. There is no per-result profile lookup, Elasticsearch dependency or unbounded materialization. Page results are not a multi-request snapshot: new rows appear on refresh, and permission changes affect later requests without retracting already downloaded content. Production-scale plan/lock profiling remains part of the later performance phase.

## Phase 13 Explore contract

Sources: `src/SocialWorld.Api/Explore/ExploreController.cs`, `ExploreRules.cs`, `ExplorePaging.cs`, `ExploreService.cs`, `ExploreContracts.cs`, and shared `Posts/ContentAccess.PublicDiscoveryPosts`. This authenticated GET brings the implemented API surface to 43 distinct OpenAPI paths.

`GET /api/explore` requires a bearer token for an existing non-suspended account. Anonymous, missing-account and suspended callers receive `401`. It accepts optional `cursor` and `limit` (default 20, maximum 50). Bad limit or cursor input returns field-level `400 ValidationProblemDetails`. Shared no-store headers and the rate limiter apply.

Successful responses use this shape:

```json
{
  "posts": [],
  "hashtags": [{ "name": "Sunrise", "postCount": 12 }],
  "suggestions": [{
    "userId": "11111111-1111-4111-8111-111111111111",
    "username": "mira_vale",
    "displayName": "Mira Vale",
    "avatarUrl": null,
    "recentPublicPostCount": 3
  }],
  "nextCursor": null,
  "hasMore": false
}
```

Popular `posts` are currently public discovery posts from the last 14 UTC days, ordered by eligible like count, then `CreatedAtUtc`, then SQL Server GUID `Id` (all descending). They reuse the established `PostView` projection with protected media and viewer-filtered engagement. Private posts stay excluded even for owners and accepted followers. Deleted, archived, suspended and either-direction blocked content is excluded before ranking.

`hashtags` and `suggestions` are populated only on the first page (no cursor). Trends count public associations from the last 7 UTC days, ordered by count descending then normalized name ascending, capped at 10. Suggestions are public accounts the caller does not follow or block, with at least one public discovery post in the popular window, ordered by that count then account creation then Id, capped at 10. Avatar URLs remain protected `/api/media/{assetId}` paths.

Cursors are opaque Data Protection values bound to Explore purpose, like score, creation time, post Id, viewer and limit. Empty, oversized, malformed, altered, cross-account and wrong-limit cursors return `400`. Continue with the same limit; restart without a cursor after changing context. Explore cursors are not interchangeable with feed, search, saved or follow cursors. Each request rechecks live policy; pages are not a multi-request snapshot.



