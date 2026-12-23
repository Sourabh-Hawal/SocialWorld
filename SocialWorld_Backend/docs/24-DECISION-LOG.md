# Architecture decision log

Updated 7 December 2026, Asia/Calcutta, with ADR-029 for Phase 21 Full regression. Required user constraints are distinguished from proposed implementation decisions; no silent stack changes. Verification and deployment outcomes are recorded in [the execution report](26-TEST-EXECUTION-REPORT.md).

## ADR-029 Phase 21 full regression release gate

- Date: 2026-12-07.
- Decision: run the complete available backend and frontend regression inventory at the Phase 21 boundary, preserve each command/result and distinguish product assertions from environment startup failures. No product code, schema migration or OpenAPI route is introduced solely to make a blocked fixture pass.
- Evidence: backend build and 228 unit tests pass; EF reports no pending model changes; the integration project discovers 346 cases but stops in `SqlServerFixture.Initialize` when `(localdb)\\MSSQLLocalDB` returns error 50. Frontend Vitest passes 85 tests in 18 files, with TypeScript, ESLint and Vite passing. Playwright lists 13 Chromium journeys, while the full run times out after 180 seconds waiting for API readiness because of the same LocalDB gate.
- Release implication: repair the LocalDB automatic instance and rerun the 346 SQL/API cases and 13 browser journeys before the Phase 22 deployment release gate. Preserve the existing 13 migrations, 36 application tables, 61 NO ACTION foreign keys, 63-path OpenAPI contract and project data; no reset or destructive repair was attempted.
- Status: implemented and documented; SQL/API/browser evidence remains environment-blocked.

## ADR-028 Phase 20 layered hardening and bounded performance claims

- Date: 2026-12-07.
- Decision: keep the existing JWT/session/CSRF, privacy, moderation, Admin, media and hub authorization model and add layered boundary controls: configurable account/IP-partitioned auth and media rate limits, validated limiter windows, API browser-isolation headers/CSP, same-origin protected-media and HTTPS external-link guards, and bounded client upload validation.
- Performance and privacy: retain keyset paging, DTO projections, existing indexes and account-scoped/bounded frontend caches. Review known Phase 8 contention and discovery substring-scan risks with focused evidence, but do not claim production latency or add speculative indexes without representative plans/load data.
- Configuration and dependencies: keep secrets external, preserve the pinned dependency set and require settings validation at startup. No migration or OpenAPI route was introduced; the schema remains 13 migrations, 36 application tables and 61 NO ACTION foreign keys with 63 paths.
- Tradeoffs: scoped rate limits may require deployment tuning; CSP intentionally applies to API/hub responses while development Swagger remains usable; uploaded media remains server-authoritatively validated. Full SQL/API/browser profiling awaits a repaired LocalDB fixture environment.
- Status: implemented on 7 December 2026. Backend unit tests pass 228/228 and focused frontend hardening/Admin/moderation tests pass 6/6. LocalDB error 50 still blocks fixture initialization; no reset or destructive repair was attempted.

## ADR-027 Phase 19 Admin policy, account controls and audit

- Date: 2026-12-03.
- Decision: reuse the existing Identity `IsSuspended` flag, authentication sessions/refresh tokens and Phase 18 `AuditLogs` for administration. Do not add a migration or duplicate account-control tables.
- Authorization and confidentiality: all statistics, account search and suspension/reactivation routes require the existing `AdminOnly` policy. User rows return bounded identity, role, creation and suspension fields; password hashes, claims, tokens and private report descriptions are never projected. Search cursors are protected and bound to administrator, query and limit.
- Suspension policy: require a trimmed 1-500 character reason, derive the actor from the bearer subject, protect self and the last active Admin, set `IsSuspended`, revoke active sessions and refresh tokens and write `AdminUserSuspended` in one serializable transaction. Reactivation clears the flag and writes `AdminUserReactivated`.
- Tradeoffs: suspension reasons are validated at the command boundary but are not copied into the existing event-only AuditLog schema; the event type/target/actor/trace record preserves the administrative decision without adding sensitive free text. Permanent account deletion and richer analytics remain outside Phase 19.
- Status: implemented on 3 December 2026. No schema migration was required; OpenAPI now contains 63 paths. Admin SQL/API fixture tests remain blocked by LocalDB error 50 before assertions.

## ADR-026 Phase 18 typed reports, confidential moderation and audit

- Date: 2026-12-02.
- Decision: add `Reports`, `ModerationActions` and `AuditLogs` as the canonical reporting/moderation model. A report uses a typed target discriminator and exactly one matching target foreign key for an active user, post or comment. Target and reason/status invariants are enforced by named SQL checks; all new foreign keys use NO ACTION.
- Privacy and abuse policy: report creation rechecks the current target visibility, suspension and both-direction block policy. Reporter identity, target details and descriptions are returned only to Moderator/Admin queue callers. Ordinary users receive no report lookup endpoint and duplicate pending reports are rejected without leaking another reporter's data.
- Moderation and concurrency: Moderator/Admin actions are restricted to Dismiss or RemoveContent. The action requires the report row-version in `If-Match`, locks the pending row, updates the report, inserts the action and writes an audit event in one transaction. Post/comment removal is supported; user-account suspension/removal is owned by Phase 19.
- Paging and records: the queue uses a Data Protection-bound status/viewer/limit cursor and newest-first keyset ordering. Audit rows retain actor, event type, optional target and trace ID for later administration and review.
- Tradeoffs: keep confidential moderation details in the API rather than exposing a public report history; retain audit rows rather than hard-delete moderation history. No automated abuse scoring, appeals workflow or account suspension is introduced in this phase.
- Status: implemented on 2 December 2026. Migration `20261201114143_ReportingModeration` and SQL artifacts are generated. LocalDB error 50 blocked the three focused SQL/API tests before fixture initialization; no reset or destructive repair was attempted.

## ADR-025 Phase 17 reels reuse posts with bounded original media

- Date: 2026-11-27.
- Decision: represent a reel as the existing `Posts` ownership/caption/privacy row with `Kind=Reel` and one protected `PostMedia` video asset. Add `ReelViews(PostId,ViewerId,ViewedAtUtc)` as a composite distinct-view table rather than duplicating likes/comments/saves or post ownership.
- Media policy: accept approved MP4/WebM container signatures only when bounded duration metadata is present and between 1 and 60 seconds; cap the original upload at 50 MiB. No paid transcoding service is introduced. Local storage keeps server-generated `posts/{owner}/{asset}` keys.
- Delivery/privacy: resolve reels through the existing live content ACL and enable ASP.NET authenticated byte-range processing. The frontend fetches a bounded protected blob with the in-memory token and revokes its object URL; every later range request is authorized again.
- Tradeoffs: container metadata validation avoids an external codec/transcoding dependency while rejecting unknown duration rather than allowing a limit bypass. SQL remains the source of truth for distinct views and shared engagement; abuse throttling and transcoding remain hardening/future work.
- Status: implemented on 27 November 2026; migration `20261127042412_Reels` and SQL artifacts are generated. LocalDB error 50 blocked applying/running the focused SQL/API/browser gates in this environment.

## ADR-001 — Stack

- Decision ID: ADR-001
- Date: 2026-10-13
- Context: User mandates .NET 10/C#14/EF10/SQL Server and exact React 19.3.0.
- Decision: Retain stack; pin installed SDK 10.0.400 locally; verify compatible package pins during foundations.
- Reason: Requirement compliance, LTS .NET, reproducible tools.
- Alternatives: Older framework/React or another database require explicit user approval.
- Advantages: Requirement compliance, LTS .NET, reproducible tools.
- Tradeoffs: Backend locked restore/build and persistence tests passed in Phase 2; Node/frontend compatibility remains a Phase 4 requirement.
- Affected components: All projects.
- Status: Required by user.

## ADR-002 — Modular monolith

- Decision ID: ADR-002
- Date: 2026-10-13
- Context: Local-first project benefits from simple operations.
- Decision: One API/SQL deployment with Domain/Application/Infrastructure/API boundaries.
- Reason: Simpler debugging/transactions/free setup.
- Alternatives: Microservices deferred.
- Advantages: Simpler debugging/transactions/free setup.
- Tradeoffs: Shared host requires disciplined boundaries.
- Affected components: Backend/operations.
- Status: Proposed baseline.

## ADR-003 — Project locations

- Decision ID: ADR-003
- Date: 2026-10-13
- Context: Shared workspace has unrelated applications.
- Decision: Use requested sibling folders; canonical docs/database/scripts under backend.
- Reason: Single documentation source, SDK scoped to project.
- Alternatives: Shared workspace-root docs rejected to avoid affecting unrelated projects.
- Advantages: Single documentation source, SDK scoped to project.
- Tradeoffs: Frontend must use relative links to backend docs.
- Affected components: Folders/global.json.
- Status: User folder names required; documentation location selected.

## ADR-004 — Identity and keys

- Decision ID: ADR-004
- Date: 2026-10-13
- Context: Secure account source and SQL relationships.
- Decision: IdentityUser/Role<Guid>; business Guid IDs; composite join keys; claims int.
- Reason: Standard account lifecycle and consistent key types.
- Alternatives: Duplicate account tables/custom hashing rejected.
- Advantages: Standard account lifecycle and consistent key types.
- Tradeoffs: Explicit Identity mappings must be verified.
- Affected components: Identity/EF/domain.
- Status: Proposed.

## ADR-005 — Browser tokens

- Decision ID: ADR-005
- Date: 2026-10-13
- Context: JWT mandatory; theft/CSRF/revocation must be addressed.
- Decision: Memory-only short JWT; hash-only rotating refresh in Secure HttpOnly cookie; server AuthSessions; CSRF+Origin validation.
- Reason: Revocation and browser privacy.
- Alternatives: localStorage and opaque Identity bearer token substitution rejected.
- Advantages: Revocation and browser privacy.
- Tradeoffs: Session lookup overhead; multi-tab refresh coordination.
- Affected components: Auth/SPA/hubs.
- Status: Proposed.

## ADR-006 — Media

- Decision ID: ADR-006
- Date: 2026-10-13
- Context: Private content must not be public static files.
- Decision: Reusable MediaAssets; outside-source local storage abstraction and authorized asset endpoints.
- Reason: Free local storage and live privacy policy.
- Alternatives: Public wwwroot uploads/cloud services deferred.
- Advantages: Free local storage and live privacy policy.
- Tradeoffs: Filesystem/SQL recovery and blob/range delivery design needed.
- Affected components: Profiles/posts/stories/reels.
- Status: Proposed.

## ADR-007 — Styling/brand

- Decision ID: ADR-007
- Date: 2026-10-13
- Context: Original accessible identity with two themes.
- Decision: CSS Modules plus centralized semantic tokens; S/orbit SVG; Inter fallback.
- Reason: Small dependency surface and consistent UI.
- Alternatives: Paid kit/exact copied UI rejected.
- Advantages: Small dependency surface and consistent UI.
- Tradeoffs: Font bundling/license and interactive accessibility remain Phase 4 work.
- Affected components: Brand/frontend.
- Status: Historical S/orbit artwork superseded by ADR-013; CSS Modules/UI token approach retained.

## ADR-008 — Pagination

- Decision ID: ADR-008
- Date: 2026-10-13
- Context: Collections can change during browsing.
- Decision: Stable timestamp+GUID keyset for feed/messages/comments/notifications; bounded offsets where suitable.
- Reason: Predictable costs and ordering.
- Alternatives: Unlimited loads and unneeded search infrastructure rejected.
- Advantages: Predictable costs and ordering.
- Tradeoffs: Opaque cursor/version/filter contract required.
- Affected components: Queries/API/UI.
- Status: Proposed.

## ADR-009 — SignalR

- Decision ID: ADR-009
- Date: 2026-10-13
- Context: Messages/notifications need live delivery.
- Decision: Persist SQL first, authorized groups/events, reconnect catch-up.
- Reason: Durable history, correct recipient control.
- Alternatives: Transient events as sole data source rejected.
- Advantages: Durable history, correct recipient control.
- Tradeoffs: Revocation/reconnect/races need testing.
- Affected components: Messaging/notifications.
- Status: Proposed.

## ADR-010 — Testing

- Decision ID: ADR-010
- Date: 2026-10-13
- Context: Security/SQL integrity need executable evidence.
- Decision: xUnit real SQL/API; Vitest/RTL; Playwright connected journeys.
- Reason: Checks user behavior and database semantics.
- Alternatives: InMemory-only integrity evidence rejected.
- Advantages: Checks user behavior and database semantics.
- Tradeoffs: Requires isolated local SQL/browser prerequisites.
- Affected components: All modules.
- Status: Proposed.

## ADR-011 — Sequencing

- Decision ID: ADR-011
- Date: 2026-10-13
- Context: EF migrations need projects before full backend phase.
- Decision: Phase 2 minimal persistence tooling; business tables per module; private-request flag in Phase 7, privacy settings/blocks in Phase 8, message notification FK in Phase 15; privacy before posts.
- Reason: Preserves EF authority and security dependency.
- Alternatives: Independent hand-written schema or moving all features earlier rejected.
- Advantages: Preserves EF authority and security dependency.
- Tradeoffs: Foundation project overlap must remain narrowly scoped.
- Affected components: Roadmap/database.
- Status: Documented refinement.

## ADR-012 — OpenAPI

- Decision ID: ADR-012
- Date: 2026-10-13
- Context: Need API docs without generator mismatch.
- Decision: ASP.NET OpenAPI10 generator plus compatible Swagger UI viewer.
- Reason: Single contract source.
- Alternatives: Two simultaneous generators rejected.
- Advantages: Single contract source.
- Tradeoffs: Security schemas/viewer versions verified in Phase 3.
- Affected components: API.
- Status: Proposed.

## ADR-013 - Approved static source logo

- Decision ID: ADR-013
- Date: 2026-10-15
- Context: User supplied the final 3D-style blue/cyan/orange S and navy/bright-blue wordmark, then explicitly requested no animation.
- Decision: Preserve the exact PNG, use static raster-in-SVG compatibility/icon/favicon views and one static reusable React component. Archive previous S/orbit SVGs.
- Reason: Keep the selected identity intact and follow the latest static-only instruction.
- Alternatives: Animation, tracing/recreation, dark recoloring and generated replacement rejected.
- Advantages: Unchanged approved pixels, no animation CPU cost, stable dimensions, accessible static fallback by default.
- Tradeoffs: Source is only 169x111; SVG wrappers do not increase resolution. Real application screens/build remain pending.
- Affected components: Frontend branding assets/component/specimen/README and project documentation.
- Status: Approved by user; isolated branding enhancement. Current phase/WBS/next module are unchanged.

## ADR-014 - Selected LocalDB foundation and guarded write tools

- Decision ID: ADR-014
- Date: 2026-10-16
- Title: Use the existing local SQL Server environment for Phase 2
- Context: The user approved Phase 2 WBS 2.1-2.9 using LocalDB and the existing MSSQL extension.
- Decision: Select `(localdb)\MSSQLLocalDB` / SocialWorldDb with Windows authentication; verified engine version is 17.0.4025.3. Retain the SQL Server provider with SQL generation compatibility 160; actual local database compatibility is 170. Restrict EF design-time writes to this exact local application target; permit only validated generated test databases through an explicit test-only opt-in.
- Reason: Use the authorized installed SQL Server engine without adding a duplicate service or affecting neighboring applications.
- Alternatives: Another local/full SQL Server instance needs reviewed configuration; replacing SQL Server is outside scope.
- Advantages: Free local workflow, actual relational constraints and narrow write/test targets.
- Tradeoffs: The LocalDB guard deliberately rejects remote/arbitrary targets. A future full SQL Server move needs host configuration, schema deployment and a separate existing-data transfer plan. Local TrustServerCertificate is not production TLS policy.
- Affected Components: SqlServerConfiguration, design-time factory, SQL scripts, integration fixture and setup documentation.
- Status: Implemented configuration; actual execution evidence is recorded separately in 26-TEST-EXECUTION-REPORT.md.

## ADR-015 - Explicit Identity V1 baseline and relational invariants

- Decision ID: ADR-015
- Date: 2026-10-16
- Title: Persist seven Identity account tables before the API foundation
- Context: EF 10 account persistence must match the approved conceptual model without starting authentication or introducing unused future tables.
- Decision: Implement Identity schema V1 with GUID user/role keys, integer claim IDs and framework composite keys; explicitly bound login/token key components to 128 and PhoneNumber to 256. Require bounded account/display fields, unique normalized username/email/role names, named defaults/checks and NO ACTION for all six Identity FKs. Seed deterministic User/Moderator/Admin roles via migration HasData.
- Reason: Make integrity enforceable by SQL Server and keep design-time/runtime schema decisions explicit.
- Alternatives: Framework-default nonunique email, implicit cascading deletes, unreviewed passkey opt-in or all conceptual tables now were rejected.
- Advantages: Coherent seven-table migration, repeatable roles and precise negative integrity tests.
- Tradeoffs: Account deletion must explicitly clean dependants. Phase 3/5 runtime DI must select IdentitySchemaVersions.Version1 and Stores.MaxLengthForKeys=128. Future schema-version changes require reviewed migrations.
- Affected Components: ApplicationUser, SocialWorldDbContext, Identity configurations, role constants, migrations, dictionary/ERD and integrity tests.
- Status: Implemented persistence and runtime Identity source; build/database/API/test outcomes are recorded in the execution report.

## ADR-016 - One migration authority and alternative installers

- Decision ID: ADR-016
- Date: 2026-10-16
- Title: Generate SQL from EF migrations and verify both installation paths
- Context: The brief requires both migrations and understandable SQL scripts without duplicate schema creation.
- Decision: EF migration/snapshot is authoritative. Generate idempotent full-schema SQL containing the same migration-history records. EF update and generated SQL are alternative installers, not two required independent schema-creation steps. Installation/role SQL retains its selected connection rather than using USE to redirect isolated tests.
- Reason: Keep fresh installs, upgrades and reviewed reference SQL consistent.
- Alternatives: Separate handwritten complete schema or manually recreating tables before replaying InitialAccounts were rejected.
- Advantages: Reproducible installation, migration-history continuity and real SQL comparison tests.
- Tradeoffs: Every later schema module must regenerate/review SQL, dictionary and ERD. Rollback requires data-loss review; the local reset script remains manual and confirmation guarded.
- Affected Components: Migrations, database/01-06 scripts, generated references, test fixtures and migration/setup guides.
- Status: Implemented workflow; actual alternative-installation test outcomes are in the execution report.

## ADR-017 - Defer development account data to Identity workflows

- Decision ID: ADR-017
- Date: 2026-10-16
- Title: Seed roles now and safe fictional accounts in Phase 5
- Context: No registration/authentication service exists in the database foundation.
- Decision: Seed only deterministic roles in Phase 2. Keep 04-seed-development-data.sql explicitly safe and deferred; create fictional users later through a Development-only Identity seed service with standard password hashing and explicit opt-in.
- Reason: Avoid insecure known administrator accounts, plaintext SQL passwords and fabricated hashes.
- Alternatives: Direct dummy account inserts or implementing authentication ahead of its phase were rejected.
- Advantages: No credentials in committed seed scripts and clear module boundaries.
- Tradeoffs: The application database has no usable login account until the approved authentication module; isolated integrity-test records do not represent supported users.
- Affected Components: Role mapping/seed SQL, deferred development seed script, authentication plan and setup/module documentation.
- Status: Implemented seed boundary; development account service remains Phase 5.

## ADR-018 - Verified database foundation and persistence guards

- Decision ID: ADR-018
- Date: 2026-10-26
- Context: The account foundation must be reviewable and safe to extend before creating the API host.
- Decision: Keep the migration-backed Identity V1 baseline, strict selected LocalDB/catalog guards and explicit UTC write validation. Reject raw CR/LF in connection strings and use strict `\A...\z` test-name anchors. Pin System.Security.Cryptography.Pkcs 10.0.13 to fix the vulnerable SqlClient transitive dependency without suppressing auditing.
- Reason: Preserve relational integrity, controlled development targets, reproducible dependencies and correct timestamp semantics.
- Alternatives: Ignoring restore advisories, silently normalizing invalid audit values or weakening isolation guards were rejected.
- Consequences: SQL datetime2 has no timezone marker, so direct SQL writers must also supply UTC. Future runtime Identity configuration must retain schema V1 and key length 128; later schema changes require migration review.
- Evidence: Locked restore and solution build pass with zero warnings/errors; 25 unit and 106 real LocalDB integration cases pass. SocialWorldDb is installed, model/history agree, all supplemental/reference queries execute, and no test databases remain. The destructive reset script was never executed.
- Status: Implemented and verified. Phase 4 Frontend Foundation is the next module and requires the continuation instruction.


## ADR-019 Phase 11 interaction and thread rules

- Date: 2026-11-19.
- Decision: use composite keys for post likes, saves and comment likes; enforce reply PostId with a composite parent FK. Keep one reply level in the API. Finalize the comment-body bound at 2000 UTF-16 code units, replacing the earlier proposed 1000-character dictionary entry.
- Reason: bounded discussions with explicit same-post integrity and predictable paginated rendering. Deleted parents retain reply structure while their stored body is redacted and identity is suppressed in tombstones.
- Concurrency: serializable ACL reads, guarded inserts, comment update locks and conditional rowversion updates. Retry only known rolled-back SQL deadlocks. Preserve idempotent likes/saves and author-only comment edits/deletes.
- Tradeoff: a read page is not a multi-request snapshot; permission changes are reflected on subsequent requests. Large-dataset query plans and lock/load profiling remain Phase 20 work.
- Status: implemented in Phase 11; command results are in the execution report.

## ADR-020 Phase 12 Unicode hashtag identity and public discovery

- Date: 2026-11-20.
- Decision: share HashtagRules across post writes and exact hashtag queries. Apply Unicode NFKC before removing one optional normalized leading #; explicit fullwidth hash is therefore accepted. Store the NFKC display spelling and its invariant-uppercase ordinal identity. Both are bounded to 1-100 UTF-16 code units. A token starts with a Unicode letter, number or underscore and may continue with combining marks. Reject malformed UTF-16, duplicate hash prefixes and invalid characters.
- Caption policy: extract ASCII # tokens at Unicode word boundaries, leaving caption text unchanged by normalization. Deduplicate explicit and extracted tags by canonical identity; allow at most 30 distinct tags across the union and preserve the existing explicit-list limit of 30. Reject overlong candidates rather than truncating them. Existing stored captions and associations are not backfilled by the migration.
- Database decision: migration 20261120060338_HashtagDiscovery gives Hashtags.NormalizedName Latin1_General_100_BIN2 collation while retaining its unique index. Existing ASCII uppercase keys remain valid. Add IX_Posts_Discovery_CreatedAtUtc_Id on (CreatedAtUtc DESC, Id DESC), filtered to DeletedAtUtc IS NULL AND ArchivedAtUtc IS NULL. Reuse the normalized hashtag unique index, reverse association index and username prefix index. The eight-migration schema still has 24 application tables plus history and 35 NO ACTION foreign keys.
- Atomicity: lock the post row before checking its rowversion, then replace caption and associations in one transaction. Guard canonical hashtag insertion with unique-key range locks acquired in ordinal order. Stale edits leave stored fields and links unchanged; concurrent normalized spellings share a canonical tag. Prepare create/edit response projections before commit so known projection failures roll back the write. Do not replay writes after ambiguous commit transport errors.
- Discovery policy: post search, exact hashtag pages and hashtag counts use only currently public, active, nonarchived, nondeleted posts allowed by both block directions. Private posts are excluded even for an owner or accepted follower. Basic private-account identity can appear in user search; private avatars and post/tag contributions remain suppressed. Use protected query/type/viewer/limit-bound newest-first keysets, default 20 and maximum 50 rows.
- Alternatives and tradeoffs: retain free SQL Server queries rather than add an external search service. NFKC compatibility folding is intentional; ordinal identity avoids SQL linguistic equivalences that the application did not define. Display-name and caption substring predicates can scan despite bounded results. Actual query plans, dataset/latency measurements, lock waits and load profiling remain Phase 20 work. Permission changes apply on each request, without a multi-request snapshot.
- Status: implemented and verified on 20 November 2026; Phase 12 records closed on 23 November. The execution report preserves command results, initial failures and remaining operating risks.

## ADR-021 Phase 13 Explore ranking, trends and suggestions

- Date: 2026-11-23.
- Decision: implement Explore as authenticated public discovery only. Popular posts are nonarchived, nondeleted, currently public posts from the last 14 UTC days, ranked by eligible like count descending, then CreatedAtUtc descending, then SQL Server GUID Id descending. Trending hashtags count public associations from the last 7 UTC days, ordered by count descending then normalized name ascending, limited to 10. Suggested users are public, non-suspended accounts the viewer does not follow or block, with at least one public discovery post in the popular window, ordered by that recent public post count, then account CreatedAtUtc, then Id, limited to 10. Trends and suggestions are returned only when the popular-posts request has no cursor.
- Privacy: reuse PublicDiscoveryPosts so private posts stay excluded even for owners and accepted followers. Apply both block directions and suspension filters before ranking, trend counts and suggestions. Avatars remain protected media URLs.
- Paging: opaque Data Protection cursors bind Explore purpose, score, CreatedAtUtc, post Id, viewer and limit. Default page size 20, maximum 50. Invalid or cross-context cursors return safe 400 field errors. No schema migration; reuse existing posts, likes, hashtags, follows, blocks and settings.
- Alternatives and tradeoffs: keep deterministic SQL ranking rather than introduce an external recommendation service. First-page-only side panels avoid repeating expensive aggregates on every scroll. Like-score keysets can change between pages when likes arrive; each request rechecks live policy without a multi-request snapshot. Production plan cost and load profiling remain Phase 20 work.
- Status: implemented and verified on 23 November 2026. The execution report preserves command results and remaining operating risks.

## ADR-022 Phase 14 notifications persistence and SignalR delivery

- Date: 2026-11-23.
- Decision: add Notifications without MessageId. Kind tinyint values are Follow=1, FollowRequest=2, FollowApproved=3, PostLike=4, Comment=5, Reply=6, PostTag=7 with CK 1-7. Index RecipientId, IsRead, CreatedAtUtc DESC, Id DESC. Producers run in the same transaction as follow/like/comment/tag writes; self and either-direction blocks skip insert. Persist first; SignalR unreadCount/notification pushes after commit are best-effort.
- API: recipient-only list/read/read-all/unread-count with Data Protection viewer/limit cursors and live visibility filtering. Hub `/hubs/notifications` uses server group `user:{id}` and JWT via Authorization or websocket `access_token` query (never logged).
- Deferred: MessageId FK, new-message kind/producer, notification preferences, mention parsing. Phase 15 owns messaging notification schema.
- Status: implemented and verified on 23 November 2026.

## ADR-023 Phase 15 direct messaging and message notifications

- Date: 2026-11-24.
- Decision: model direct conversations with a canonical SHA-256 unordered pair key plus extensible ConversationMembers. Messages use a composite sender-membership FK, a bounded plain-text body, and a unique `(ConversationId, SenderId, ClientMessageId)` idempotency index. Read receipts use `(MessageId, UserId)` and all messaging FKs use NO ACTION.
- Paging: conversation and history endpoints use newest-first timestamp/GUID keysets protected with Data Protection and bound to the resource, viewer and limit. Limits default to 20 and cap at 50.
- Privacy and delivery: active membership and both block directions are checked for every read/write. Message and Kind 8 notification rows commit together; SignalR `/hubs/messages` publishes only after commit, with SQL history authoritative on reconnect. JWT query tokens are accepted only for the two authorized hubs.
- Frontend: use the official open-source `@microsoft/signalr` client with automatic reconnect and polling fallback. Keep client message IDs stable across retries, render bodies as text and keep query caches account-scoped.
- Tradeoffs: one-to-one creation uses serializable canonical-pair protection; concurrent sends use the unique idempotency gate under read-committed transaction scope to avoid range-lock timeouts. Group messaging, attachments and message search remain later phases.
- Status: implemented and verified on 24 November 2026; migration `20261123115144_DirectMessaging` is applied and Phase 15 is signed off.

## ADR-024 Phase 16 stories as protected expiring media

- Date: 2026-11-26.
- Decision: add `Stories`, `StoryMedia` and `StoryViews` rather than overload post rows. A story stores server UTC creation/expiry/deletion timestamps; one or more finalized `MediaAssets` are linked by position, and `(StoryId, ViewerId)` records one distinct viewer with a latest viewed timestamp.
- Lifetime and cleanup: story reads require `ExpiresAtUtc > now` at the exact UTC boundary and recheck deletion, suspension, private-follow and both-direction block policy. Owner deletion and the bounded expiry sweep remove media/view references transactionally, then delete local files after commit. Reads remain safe if a sweep is delayed.
- Media delivery: story assets use the existing protected `/api/media/{assetId}` route and filesystem boundary. The frontend fetches authenticated blobs and revokes object URLs; no static or signed public story URL is introduced. Phase 17 owns deeper codec/duration/range inspection.
- Alternatives and tradeoffs: retain SQL tombstones and live policy checks instead of a destructive scheduled delete. This preserves auditability and makes expiry deterministic at read time, while cleanup work remains bounded and needs an operational scheduler in production. No Redis, queue or paid media service is required.
- Status: implemented and focused-verified on 26 November 2026; migration `20261126063136_Stories` is applied and Phase 16 is signed off. Full integration/browser reruns await repair of the LocalDB automatic instance.
