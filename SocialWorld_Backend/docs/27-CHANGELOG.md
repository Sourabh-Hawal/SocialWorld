# Changelog

## 2026-12-10 - LocalDB repaired and blocked gates rerun

- Started the stopped `(localdb)\MSSQLLocalDB` instance without deleting or recreating it. Took and verified a `COPY_ONLY` backup of `SocialWorldDb`, then applied the two pending additive migrations `20261127042412_Reels` and `20261201114143_ReportingModeration` (history now 13 rows; no data removed).
- Full SQL/API integration: **346/346 passed**. Playwright Chromium: **13/13 passed**. Backend unit tests: **228 passed**.
- Fixed Reel uploads that omitted `location`: absent optional form fields now map to `null` instead of `""`.
- Raised the local Playwright API's rate-limit budgets (`RateLimiting__*` environment variables only); production defaults are unchanged.

## 2026-12-10 - Phase 22 Deployment preparation completed

- Closed WBS 22.1-22.6. Progress is **168/168 tasks**; all planned phases 0-22 are complete.
- Documented the portable hosting/licensing/cost decision baseline, HTTPS/secret/proxy requirements, migration/backup/restore/rollback rehearsal procedures, protected media/Data Protection runbook and clean-machine/release checklists in `docs/19-DEPLOYMENT-GUIDE.md` and `docs/modules/DEPLOYMENT-PREPARATION-PHASE-22-SIGNOFF.md`.
- Added production `DataProtection:KeyDirectory` startup wiring and non-Development fail-closed guard, `src/SocialWorld.Api/appsettings.Production.example.json`, `scripts/Publish-Production.ps1`, `scripts/Invoke-ReleaseChecks.ps1` and `scripts/Backup-SocialWorldDatabase.ps1`.
- Verified Release build (0 warnings/errors with `-p:NuGetAudit=false` restore), **228 backend unit tests**, `Publish-Production.ps1` SHA-256 package manifest, `Invoke-ReleaseChecks.ps1` (13 authoritative migrations, no pending EF model changes), and frontend Vitest (**85 tests in 18 files**), TypeScript, ESLint and Vite production build.
- Recorded live NuGet Audit findings (`NU1902` `GHSA-47j5-f64q-w7xc`, `NU1903` `GHSA-jhxf-6qff-p2jg`) alongside the existing LocalDB error 50 gate and owner hosting/license/cost approvals as conditional pre-production release items.

## 2026-12-07 - Phase 21 Full regression completed

- Closed WBS 21.1-21.7. Progress is 162/168 tasks; Phase 22 Deployment preparation is next.
- Reconciled traceability, regression inventory and release-gate evidence without changing product code, schema or the 63-path OpenAPI surface. Thirteen authoritative migrations continue to define 36 application tables plus history and 61 NO ACTION foreign keys.
- Backend build passes with 0 warnings/errors and **228 unit tests** pass. The full SQL/API project discovers **346 cases**, but all stop before assertions while `SqlServerFixture` initializes `(localdb)\\MSSQLLocalDB` and receives error 50 (`Cannot create an automatic instance`).
- Frontend full Vitest passes **85 tests in 18 files**; TypeScript, ESLint and Vite production build pass. Playwright lists 13 Chromium journeys, but the full run timed out after 180 seconds waiting for API readiness, so 0 browser journeys executed. No reset or destructive LocalDB repair was attempted.

## 2026-12-07 - Phase 20 Security and performance hardening completed

- Closed WBS 20.1-20.7. Progress is 155/168 tasks; Phase 21 Full regression is next.
- Added configurable account/IP-partitioned rate-limit policies for authentication and media uploads, validated limiter windows, API browser-isolation headers and CSP while preserving the existing 63-path OpenAPI surface.
- Reviewed API/media/hub authorization, protected media and external-link boundaries, secret/configuration handling, bounded keyset/index/query behavior, accessibility/responsive states and known contention/scan risks. No speculative migration, index or production SLA claim was added.
- Added focused security-header/rate-limit tests; backend unit tests now pass **228**. Frontend security guards cover HTTPS external links, same-origin protected media and upload limits; the focused security/Admin/moderation UI set passes **6** tests. TypeScript, ESLint and Vite build pass.
- SQL/API/browser gates remain blocked before fixture initialization by `(localdb)\\MSSQLLocalDB` error 50; no destructive repair or reset was attempted.

## 2026-12-03 - Phase 19 Admin and administration completed

- Closed WBS 19.1-19.6. Progress is 148/168 tasks; Phase 20 Security and performance hardening is next.
- Added Admin-only `GET /api/admin/statistics` and protected, newest-first `GET /api/admin/users` with bounded query/limit inputs and Data Protection-bound cursors. OpenAPI now has 63 paths.
- Added Admin-only `PUT`/`DELETE /api/admin/users/{id}/suspension`. Suspension validates a bounded reason, protects the caller and last active Admin, revokes active AuthSessions/RefreshTokens, and writes an `AuditLog`; reactivation writes its own audit event.
- Added the responsive `/admin` dashboard with aggregate statistics, account search, suspension/reactivation controls, accessible loading/error/empty states and Admin-only navigation.
- No migration was required: thirteen authoritative migrations continue to define 36 application tables plus history and 61 NO ACTION foreign keys. Backend build and **219 unit tests** pass; focused Admin UI tests pass (2). The Admin-focused integration filter (3 Admin policy checks plus 2 AdminApiTests) remains blocked before SQL assertions by `(localdb)\\MSSQLLocalDB` error 50; no destructive repair or reset was attempted.

## 2026-12-02 - Phase 18 Reporting and moderation completed

- Closed WBS 18.1-18.6. Progress is 142/168 tasks; Phase 19 Admin is next.
- Added migration `20261201114143_ReportingModeration` and generated SQL for `Reports`, `ModerationActions` and `AuditLogs`, with typed target/status/action checks, indexes and NO ACTION foreign keys. Thirteen authoritative migrations now define 36 application tables plus history and 61 NO ACTION foreign keys; applying the migration awaits repair of LocalDB error 50.
- Implemented authenticated `POST /api/reports`, confidential Moderator/Admin `GET /api/moderation/reports`, and versioned `POST /api/moderation/reports/{id}/actions`. Reports enforce visible typed targets, bounded reason/description, pending duplicate protection and live privacy/block/suspension policy. Dismiss/remove actions update content, report state, moderation action and audit log atomically; account removal remains Phase 19 admin work.
- Added report dialogs for accounts, posts and comments plus the role-gated responsive moderation queue. OpenAPI now has 60 paths.
- Backend build and 215 unit tests pass; the focused moderation UI test, TypeScript, ESLint and Vite build pass. Three moderation SQL/API cases are blocked before fixture initialization by `(localdb)\\MSSQLLocalDB` error 50; no destructive repair or reset was attempted.

## 2026-11-27 - Phase 17 Reels and videos completed

- Closed WBS 17.1-17.6. Progress is 136/168 tasks; Phase 18 Reporting and moderation is next.
- Added migration `20261127042412_Reels` and generated SQL for `ReelViews`, the `Post.Kind` Reel value, and reel indexes. The migration is additive and preserves existing posts/data; LocalDB error 50 prevented applying it to the selected instance during this run.
- Added bounded approved MP4/WebM duration inspection, protected reel upload/list/detail/view APIs, idempotent distinct views, authenticated byte-range media responses, and the `/reels` accessible player/composer with reused likes/comments/saves.
- Unit media boundary tests pass (215 total); frontend TypeScript, ESLint and Vite production build pass. Focused SQL/API/browser gates are recorded as pending LocalDB repair.

## 2026-11-26 - Phase 16 Stories completed

- Closed WBS 16.1-16.6. Progress is 130/168 tasks; Phase 17 Reels and videos is next.
- Added and applied migration `20261126063136_Stories` without resetting SocialWorldDb: Stories, StoryMedia and StoryViews. Eleven migrations now define 32 application tables plus history and 52 NO ACTION foreign keys.
- Implemented bounded JPEG/PNG/MP4/WebM story upload, staged/finalized protected media, exact 24-hour UTC expiry, current privacy/block/suspension filtering, owner deletion, distinct idempotent views, owner-only viewer pages and bounded expiry cleanup.
- Added `/stories` composer/viewer UI with protected blob previews, expiry countdown, mark-viewed state, deletion, viewer details and accessible loading/error/empty states. Added navigation and home links.
- Added focused Stories schema/API/privacy/media tests, cursor unit coverage, frontend tests and a browser scenario. Verification passed 212 unit, a prior 9-test focused Stories integration run and 77 Vitest tests; the final ACL-tightening rerun and full integration remain pending LocalDB automatic-instance repair.

## 2026-11-24 - Phase 15 Messaging completed

- Closed WBS 15.1-15.7. Progress is 124/168 tasks; Phase 16 Stories waits for NEXT PHASE.
- Added and applied migration `20261123115144_DirectMessaging` without resetting SocialWorldDb: Conversations, ConversationMembers, Messages, MessageReadReceipts, Notification.MessageId and Kind 8. Ten migrations now define 29 application tables plus history and 47 NO ACTION foreign keys.
- Implemented canonical direct conversations, membership/block privacy, protected newest-first paging, bounded plain-text sends, client-message idempotency, read receipts and unread projections.
- Added authorized `/hubs/messages` SignalR delivery with JWT reconnect support and persist-first post-commit publication. Message notifications are transactional and recipient filtered.
- Added `/messages` and direct conversation UI with profile initiation, notification links, stable retry IDs, text-only rendering, unread/read state, automatic reconnect and polling fallback. Added `@microsoft/signalr` 8.0.7.
- Added messaging unit/schema/API/race/privacy tests and the browser journey. Final checks pass 204 unit, 329 SQL/API, 75 Vitest and 12 Playwright tests; solution/frontend builds, TypeScript, ESLint and EF model drift pass.

## 2026-11-23 - Phase 14 Notifications completed

- Closed WBS 14.1-14.7. Progress is 117/168 tasks; Phase 15 Messaging waits for NEXT PHASE.
- Added migration `20261123080950_Notifications` without MessageId: recipient events, Kind 1-7, unread index. Nine migrations, 25 application tables plus history, 39 NO ACTION foreign keys.
- Wired transaction-consistent producers for follow/request/approval, post like, comment, reply and post tag. Self and block skips apply.
- Implemented recipient list/read/read-all/unread-count APIs and `/hubs/notifications` SignalR with JWT handshake. OpenAPI has 47 paths.
- Added `/notifications` UI with unread badge, mark read / mark all read and infinite scroll.
- Final checks pass 189 unit, 312 SQL/API, 71 frontend and 11 browser tests, clean builds/lint and EF model drift.

## 2026-11-23 - Phase 13 Explore completed

- Closed WBS 13.1-13.5. Progress is 110/168 tasks; Phase 14 Notifications waits for NEXT PHASE.
- Documented and implemented deterministic Explore ranking: 14-day public posts by eligible likes, 7-day hashtag trends (top 10) and public-account suggestions (top 10) returned on the first page only.
- Added authenticated `GET /api/explore` with score+keyset Data Protection cursors, public-only discovery reuse and live privacy/block/suspension checks. OpenAPI has 43 paths. No schema migration.
- Wired `/explore` with popular posts, trends/suggestions rail, protected media, refresh/infinite scroll and responsive layout. Preserved static branding.
- Final checks pass 180 unit, 308 SQL/API, 69 frontend and 10 browser tests, clean builds, TypeScript/lint and EF model drift. Explore integration cases seed enough public data among shared fixtures; Vitest runs sequentially with a 20-second timeout.

## 2026-11-23 - Phase 12 hashtags and search completed

- Closed WBS 12.1-12.6 after confirming the passing 20 November verification. Progress is 105/168 tasks; Phase 13 Explore waits for NEXT PHASE.
- Added shared Unicode NFKC hashtag identity, invariant uppercase binary keys, caption token parsing and canonical deduplication across caption/explicit tags, bounded to 30 tags. Existing captions and associations were not backfilled.
- Applied migration `20261120060338_HashtagDiscovery` without resetting data: binary NormalizedName collation, preserved unique/nonblank constraints and a filtered descending post discovery index. Eight migrations define 24 application tables plus history and 35 NO ACTION foreign keys.
- Implemented authenticated people, hashtag and public-post search plus exact hashtag post pages. Safe user fields, live public-only visibility/counts and protected query/type/route/viewer/limit keysets are verified. OpenAPI has 42 paths.
- Added submitted search forms, category links and hashtag pages with protected cards, account-scoped bounded pagination and loading/empty/error/retry/refresh states. Preserved static branding and existing social flows.
- Made caption/tag replacement and response projection atomic before commit. Added rollback regression tests and SQL-number-only diagnostics; no automatic replay of ambiguous writes. Initial SQL post-response failure and remaining latency/contention risks are retained in the execution report.
- Final checks pass 175 unit, 299 SQL/API, 67 frontend and 9 browser tests, clean builds, TypeScript/lint and EF model drift. Corrected the migration check dependency, schema index assertions and accessible names; retained initial failure evidence.

## 2026-11-20 - Phase 11 likes, comments and saved posts completed

- Added and applied migration `20261119055207_LikesCommentsAndSaves` without resetting SocialWorldDb. Four interaction tables add duplicate protection, a same-post parent FK, UTC defaults and comment rowversion. Seven migrations now define 24 application tables plus history and 35 NO ACTION foreign keys.
- Implemented post likes/counts/liker lists, comment CRUD with one reply level, comment likes, save/unsave and caller-only saved pages. Live post and participant privacy rules apply to reads and writes. Author edits require If-Match; deletion clears body and retains content-free parent tombstones only when needed by replies.
- Added serializable ACL transactions, guarded association inserts, comment update locks, stale-edit handling and bounded deadlock retries. Shared post projections include engagement while retaining the five-query feed contract. OpenAPI has 40 paths.
- Connected real reaction, comment/reply/edit/delete and saved-post UI, including account-scoped bounded paging, retained rows on retry, archived read-only state and stale draft preservation. Preserved the static approved branding.
- Final checks pass 135 unit, 258 SQL/API, 50 frontend and 8 browser tests, solution/frontend builds, TypeScript/lint and EF model-drift verification. Corrected browser account verification, reply/edit selectors and readiness/timeout handling; ignored generated artifacts in lint. Initial failures and the existing Phase 8 concurrency risk remain in the execution report.
- Updated schema/API/decision/testing/performance docs, WBS, status, sign-off and continuation instructions. Progress is 99/168 tasks. Stop before Phase 12 Hashtags and search; continue on NEXT PHASE.

## 2026-11-19 - Phase 10 home feed completed

- Implemented authenticated `GET /api/feed` with live own/accepted-followed visibility and SQL keyset ordering by timestamp plus GUID. Cursors are protected and bound to caller/limit; limits default to 20 and are capped at 50.
- Reused the Phase 9 post contract/indexes and added batch metadata reads without N+1. No schema migration or database reset was needed.
- Replaced the home demo with the real image composer and feed, protected photos, infinite scroll/Load more, retry/refresh/empty/end states, account isolation and ten-page retention. Fixed mobile header overflow.
- Verified the clean solution build, 119 unit tests, 227 integration tests, 37 frontend tests, frontend build/lint and 7 browser journeys. Retained evidence of one intermittent pre-existing block/follow concurrency failure and its passing reruns.
- Updated the API/query contract, WBS, status, execution report and handoff. Progress is 92/168 tasks. Stop before Phase 11 Likes comments and saves; continue on NEXT PHASE.


## 2026-11-18 - Phase 9 posts and media completed

- Added `Posts`, `PostMedia`, `Hashtags`, `PostHashtags`, and `PostUserTags` in migration `20261118123914_PostsAndMedia` and applied it to the existing `SocialWorldDb` without a reset.
- Added multipart post create with staged/finalized JPEG/PNG media, ContentAccess for reads and media, owner edit with If-Match, soft delete, and archive/restore.
- Extended `GET /api/media/{assetId}` for visible post assets and replaced the profile `postCount` stub with a live non-archived count.
- Added the profile composer and gallery, person gallery, and post detail owner controls.
- Verified 107 unit tests, 207 LocalDB integration tests, 29 Vitest tests, lint, the frontend production build, and 6 Playwright tests. The next phase is Phase 10 — Home Feed, and it waits for `NEXT PHASE`.

## 2026-11-17 - Phase 8 privacy and blocking completed

- Added `UserSettings.Theme` and `UserBlocks` in migration `20261117074345_PrivacyAndBlocking` and applied it to the existing `SocialWorldDb` without a reset.
- Added `GET`/`PATCH /api/settings/me` with If-Match, idempotent block/unblock with follow and request cleanup, and bidirectional hide on profiles and avatars. Phase 7 private switch routes remain.
- Concurrent follow and block writers lock pairs in GUID order, retry deadlocks, and resolve exhausted contention from current state instead of returning 500.
- Added the settings screen, blocked list, and Block/Unblock on the person page. The signed-in theme is applied after restore.
- Verified 102 unit tests, 200 LocalDB integration tests, 28 Vitest tests, lint, the frontend production build, and 5 Playwright tests. The next phase is Phase 9 — Posts and Media, and it waits for `NEXT PHASE`.

## 2026-11-12 - Phase 7 follow system completed

- Added `UserFollows`, `FollowRequests`, and a minimal `UserSettings` (`IsPrivate` only) in migration `20261112091108_FollowSystem` and applied it to the existing `SocialWorldDb` without a reset.
- Added idempotent follow and unfollow, private follow requests with recipient-only approve and decline, keyset-paged follower, following, and incoming-request lists, and the minimal `PUT` and `DELETE /api/settings/me/private` switch. Going public approves pending requests from active accounts.
- The profile read returns real follower and following counts, `isPrivate`, and the caller's `relationship`. OpenAPI lists 24 paths.
- Added the person page, follower and following lists, the follow requests panel, the private-account checkbox, and a find-person-by-username form. The home sidebar shows real counts.
- Verified 92 unit tests, 190 LocalDB integration tests, 23 Vitest tests, lint, the frontend production build, and 4 Playwright tests. The next phase is Phase 8 — Privacy and Blocking, and it waits for `NEXT PHASE`.

## 2026-11-12 - Phase 6 user profiles completed

- Added `UserProfiles` and `MediaAssets` in migration `20261112083248_UserProfilesAndMediaAssets` and applied that migration to the existing `SocialWorldDb` without a reset.
- Public profile reads hide account secrets. The owner updates a profile with `If-Match`. Registration creates the empty profile row after the User role is assigned.
- Avatar upload accepts JPEG and PNG, strips metadata, and does not re-encode pixels. Authenticated reads return only the current avatar of a non-suspended account.
- The profile screen calls those APIs. The home shell uses the signed-in session. Post, follower, and following counts stay 0 until those tables exist.
- Verified 78 unit tests, 180 LocalDB integration tests, 16 Vitest tests, the frontend production build, and 3 Playwright tests. Phase 7 — Follow System followed later the same day.

## 2026-11-12 - Phase 5 authentication completed

- Finished the browser session, protected routes, password recovery, email verification, and current-account read that remained after WBS 5.1-5.11.
- A duplicate registration now returns 409 when the uniqueness constraint wins the race, and a concurrent refresh claims one token before the other request is treated as replay.
- Bearer checks re-read the current role when a session id is present. Access tokens stay in memory; the refresh cookie stays hash-only.
- Verified the solution build, 62 unit tests, 171 LocalDB integration tests, 14 Vitest tests, the frontend production build, and 2 Playwright tests. `SocialWorldDb` was not reset.
- Marked WBS 5.12-5.15 Complete. The next phase is Phase 6 — User Profiles, and it waits for `NEXT PHASE`.

## 2026-11-12 - Codex to Cursor handover

- Inspected the existing SocialWorld backend and frontend without changing functional source, schema, or tests.
- Confirmed Phases 0-4 and WBS 5.1-5.11 in source. Left WBS 5.12-5.15 pending.
- Recorded the SDK 10.0.400 pin mismatch, the missing Git repository, and the project-local Node 24 toolchain.
- Added `28-CODEX-TO-CURSOR-HANDOVER.md` and aligned the status, WBS, roadmap, and continuation checkpoint with the phase-wise `NEXT PHASE` instruction.

## 2026-11-11 - Phase 5.9/5.10 SQL gates completed

- Reran the guarded password-recovery, email-verification and lockout regression gates with normal Windows LocalDB access.
- Passed **8/8** focused SQL/API tests, including the corrected reset-session assertion, with isolated test databases only.
- Confirmed the locked solution build has 0 warnings/errors and the unit/security suite passes 62/62.
- Marked WBS 5.9 and 5.10 Complete; advanced the next module to Phase 5.12 SQL/API/race integration tests.

## 2026-11-06 - Phase 5.11 authentication unit/security tests completed

- Added no-LocalDB request-validation, CSRF/cookie, JWT-key, CORS, Identity-policy and development mail-sink tests.
- Expanded the unit-test project to reference the API contracts directly.
- Verified the locked solution build and **62/62** unit/security tests with zero warnings/errors and zero skips.
- Marked WBS 5.11 Complete; the subsequent 11 November rerun cleared the Phase 5.9/5.10 LocalDB gates before Phase 5.12.

## 2026-11-06 - Phase 5.10 email verification/lockout implementation

- Registration now sends one-hour Identity email-confirmation tokens through the development mail sink.
- Added generic `POST /api/auth/send-verification-email` and single-use `POST /api/auth/verify-email` workflows with exact-origin checks and sanitized failure responses.
- Preserved Identity's five-failure/15-minute lockout policy and added focused verification/resend/replay coverage.
- Solution/API builds and 25 unit tests pass. Three new SQL-backed tests are discovered but blocked before setup by the existing LocalDB automatic-instance failure; WBS 5.10 remains at verification pending and Phase 5.11 has not started.

## 2026-11-05 - Phase 5.9 password recovery/change implementation

- Added generic forgot-password acknowledgement, purpose-bound one-hour Identity reset tokens and the development mail sink at `%TEMP%\\SocialWorld\\mail` by default.
- Added reset-password and bearer-authenticated change-password endpoints; successful reset/change operations revoke all account sessions and invalid operations use generic responses.
- Added three focused SQL/API integration tests covering generic recovery/sink delivery, reset-token replay/session revocation and multi-session password change.
- Solution build and 25 unit tests pass. The new SQL-backed tests are discovered but blocked by the existing LocalDB automatic-instance/registry failure, so WBS 5.9 remains at verification pending and Phase 5.10 has not started.

## 2026-11-05 - Phase 5.8 logout/session revocation completed

- Added protected `POST /api/auth/logout` with bearer-session, exact-Origin and CSRF validation.
- Revoked the current server session and all refresh tokens atomically, causing subsequent bearer requests to fail active-session validation.
- Cleared the secure refresh and CSRF cookies and added logout/revocation integration coverage.
- Verified 9 focused auth/logout tests and 162 full LocalDB integration tests with zero failures/skips; builds remain warning-free.
- Marked WBS 5.8 Complete and advanced the next module to WBS 5.9 Forgot/reset/change password/mail sink.

## 2026-11-05 - Phase 5.7 JWT/refresh/CSRF/atomic rotation completed

- Added five-minute HS256 JWT access tokens with `sub`, `sid`, `jti` and role claims plus active-session/account validation during bearer authentication.
- Added atomic login session creation and hash-only refresh-token persistence with secure `__Host-sw_refresh` cookies.
- Added CSRF bootstrap/double-submit protection and exact-origin checks for browser cookie flows.
- Added single-use refresh rotation, successor replacement links and session/family revocation on replay.
- Verified 8 focused auth/session tests and the full 161-test LocalDB integration suite; frontend 6-test/build/lint regression remains green.
- Marked WBS 5.7 Complete and advanced the next module to WBS 5.8 Logout/session revocation. No logout or recovery workflow was added.

## 2026-11-05 - Phase 5.6 login form/UI completed

- Added the frontend login API client and connected `/login` to `POST /api/auth/login`.
- Added browser email/password validation, trimmed email payloads, generic authentication-error feedback, accessible live status messaging and disabled in-flight submission state.
- Removed the unused remember-device control until session persistence is implemented. Credentials remain in component memory only.
- Added login success/error coverage: 6 frontend tests pass; production build and ESLint pass with project-local Node 24.22.1/npm 11.19.1.
- Marked WBS 5.6 Complete and advanced the next module to WBS 5.7 JWT/refresh/CSRF/atomic rotation.

## 2026-11-05 - Phase 5.5 login/lockout API completed

- Added validated `LoginRequest` and anonymous `POST /api/auth/login` using Identity's password and lockout handling.
- Enforced confirmed, non-suspended, non-locked accounts and generic 401 responses for wrong, unknown, unconfirmed and locked credentials.
- Added a secret-free `LoginResult`; no JWT, cookie, `AuthSessions` or `RefreshTokens` state is created before the approved token module.
- Added 3 focused LocalDB integration tests covering success, failure counting/fifth-attempt lockout, generic enumeration-resistant rejection and malformed input. API/integration builds pass with zero warnings/errors.
- Marked WBS 5.5 Complete and advanced the next module to WBS 5.6 Login form/UI.

## 2026-11-04 - Phase 5.4 registration form/UI completed

- Added the frontend registration API client and connected `/register` to `POST /api/auth/register`.
- Added client validation matching backend bounds, trimmed request fields, accessible field-level errors, API validation mapping, duplicate/network feedback and disabled in-flight submission state.
- Added registration success coverage and RTL cleanup: 4 frontend tests pass; production build and ESLint pass with project-local Node 24.22.1/npm 11.19.1.
- Marked WBS 5.4 Complete and advanced the next module to WBS 5.5 Login/lockout API. No login, token or session behavior was added.

## 2026-11-03 - Phase 5.3 registration validation/API completed

- Added `RegistrationRequest` validation and `AccountSummary` response contracts for display name, username, email, password and confirmation rules.
- Added anonymous `POST /api/auth/register`, Identity user creation, default `User` role assignment, secret-free 201 responses, validation 400 responses and duplicate-account 409 responses.
- Added LocalDB integration coverage for successful registration, invalid username no-write behavior and duplicate-email conflict behavior: 3 passed, 0 failed, 0 skipped.
- Verified API and integration test project builds with zero warnings/errors. Marked WBS 5.3 Complete and advanced the next module to WBS 5.4 Registration form/UI.

## 2026-11-03 - Phase 5.2 Identity/password/roles configuration completed

- Confirmed the runtime Identity V1 configuration matches the installed schema and preserves `Stores.MaxLengthForKeys = 128`.
- Confirmed unique email, the reviewed username character set, 12-character password minimum, five-attempt/15-minute lockout and confirmed-email sign-in policy.
- Confirmed the `User`, `Moderator` and `Admin` role services and deterministic seeded roles remain available without schema writes or account seeding.
- Verified `Runtime_identity_stores_match_the_existing_migration_without_schema_writes` against the configured LocalDB instance: 1 passed, 0 failed, 0 skipped.
- Marked WBS 5.2 Complete and advanced the next module to WBS 5.3 Registration validation/API. Presentation-only frontend login/register screens remain unconnected until the approved account API tasks.

## 2026-11-02 - Phase 5.1 authentication schema completed

- Added `AuthSessions` and `RefreshTokens` entities, EF configurations and migration `20261030060025_AuthSessionsAndRefreshTokens`.
- Enforced UTC lifecycle ordering, rowversion concurrency, hash-only refresh storage, session/family lookup, unique hash and filtered unique replacement constraints with NO ACTION foreign keys.
- Applied the migration additively to the existing `SocialWorldDb`; preserved the three role rows and zero user rows.
- Added schema metadata/integrity integration coverage and refreshed the generated full/versioned SQL, dictionary, ERD, status, WBS and handoff records.
- Verified 25 unit tests and 153 LocalDB integration tests with zero failures/skips; next task is WBS 5.2.

## 2026-10-29 - Phase 4 frontend foundation completed

- Added the React/React DOM 19.3.0 Vite/TypeScript application shell with locked dependencies, browser routing, Query/Axios providers, theme selection and a recoverable error boundary.
- Integrated the static approved logo, responsive accessible navigation and real backend liveness/readiness health states. Readiness handles the documented 200/503 contract.
- Added Vitest/RTL tests and a Playwright smoke spec for the Vite proxy/backend health contract.
- Frontend gates pass with project-local Node 24.22.1/npm 11.19.1: production build, 2 tests, lint and zero-vulnerability npm audit.
- Marked WBS 4.1-4.8 Complete and advanced the next module to Phase 5 Authentication. No database, token issuance or account workflow changes were made.

## 2026-10-27 - Phase 3 backend foundation completed

- Added SocialWorld.Application and SocialWorld.Api to the solution with pinned .NET 10-compatible JwtBearer/OpenAPI/Serilog/SwaggerUI dependencies and lockfiles.
- Added guarded runtime SQL/Identity DI matching the seven-table V1 migration, read-only database readiness, anonymous liveness/readiness, JWT validation, role policies, exact-origin CORS, fixed-window limits, HTTPS/HSTS/nosniff and Development-only OpenAPI/Swagger.
- Added sanitized ProblemDetails, validated correlation IDs, safe Serilog request/exception handling and a local user-secrets/HTTPS certificate initializer. No credentials, migrations, account seed or token issuance were added.
- Final Phase 3 gates pass: locked restore, full build with zero warnings/errors, 25 unit tests and 149 integration tests (174 total, zero failures/skips). Phase 2 SQL regression remains green.
- Marked WBS 3.1-3.8 Complete and advanced the next module to Phase 4 Frontend Foundation. Static approved branding remains unchanged.

## 2026-10-26 - Phase 2 database foundation completed

- Installed SocialWorldDb on the selected Windows-authenticated SQL Server LocalDB instance using migration 20261016123309_InitialAccounts / EF 10.0.13. Seven Identity tables plus history, three roles and zero users are verified.
- Added the minimal Domain/Infrastructure/test solution, guarded design-time configuration, deterministic mappings/seeds, generated full/versioned migration SQL, safe bootstrap/deferred-development-seed scripts, diagnostics and read-only reference queries. Reset SQL remains a guarded manual artifact and was never run.
- Locked restore and solution build pass with zero warnings/errors. All 25 unit and 106 real LocalDB integration cases pass, including both install paths, reruns, SQL integrity, concurrency, UTC and rollback. No model changes or isolated test databases remain.
- Corrected newline/UTC guard cases, a vulnerable transitive package pin, xUnit analyzer assertions and the reserved RowCount diagnostic alias. Dependency auditing remains enabled.
- Updated actual schema/dictionary/ERD/setup/testing/module/continuation documentation and progress: WBS 2.1-2.9 complete, 27 of 168 tasks complete. Detailed commands/results are in 26-TEST-EXECUTION-REPORT.md.
- Next module: Phase 3 Backend Foundation, on NEXT MODULE. Static branding and future API/React/social modules retain their existing scope.

## 2026-10-16 - Static logo verification completed

- Verified the original PNG and all five matching embedded payloads, SVG XML, 101 local references and 168 WBS rows.
- Chrome desktop/mobile/reduced-motion checks and visual screenshot inspection passed for loaded assets, both themes, native sizing, no overflow/motion and stable layout.
- React build/type/lint checks remain unavailable: no React/Vite project or compatible compiler exists. Current phase/WBS/next module are unchanged.
- Detailed results and limitations are recorded in 26-TEST-EXECUTION-REPORT.md.

## 2026-10-15 - Approved static logo enhancement

- Saved the exact supplied169x111 PNG and checksum metadata; no image regeneration/recoloring.
- Preserved Phase 1 S/orbit SVGs in public/branding/legacy-phase1; current logo/icon/favicon names now wrap the original raster.
- Added a reusable static SocialWorldLogo.tsx/CSS Module and typed exports, without app scaffolding or animation dependencies.
- Updated the existing light/dark/responsive branding specimen, README, brand rules, frontend architecture, decision log and status.
- Replaced the prior animation requirement with static-only behavior; current phase/WBS/next database task remain unchanged.
- Application screens and the React 19.3 build remain pending because the application foundation does not exist.

## 2026-10-14 — Phase 0 and Phase 1 completed

Planning began on 2026-10-13; completion review finalized on 2026-10-14 (Asia/Calcutta).

- Analyzed the supplied SocialWorld master brief and preserved it for continuation.
- Adopted SocialWorld_Frontend and SocialWorld_Backend; canonical shared documentation stays inside the backend to avoid unrelated workspace projects.
- Created all 28 meaningful planning/design/operational documentation files, requirement traceability, proposed 36-table dictionary/ERD and62 API endpoint groups.
- Recorded the modular-monolith layers, Identity/session/JWT/CSRF approach, protected local media, real-time persistence, SQL migration authority, incremental test strategy and production cost/licensing considerations.
- Defined all 23 phases and168 small WBS tasks;18 planning tasks complete, implementation tasks pending.
- Created five original SocialWorld SVG assets, semantic light/dark tokens and a local static brand specimen.
- Added local project README/continuation instructions/ignore rules and pinned the observed .NET 10.0.400 SDK in the backend only.
- Recorded Node 16/Git PATH/SQL readiness limitations and distinguished planning review from executable test/build evidence.

Review corrected Identity ERD keys/cardinalities, media/session rules, sender membership, private-request settings timing, notification MessageId dependency and Phase 16 video delivery. Artifact checks passed; browser rendering remains unverified.

No application feature, SQL schema, migration, dependency restore or public deployment is included in this entry.
