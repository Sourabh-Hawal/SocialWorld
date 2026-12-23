# Testing strategy

Status, 23 November 2026: Phases 0-14 are complete. Final Phase 14 verification passes 189 unit, 312 SQL/API integration, 71 frontend and 11 browser tests: 583 tests in total. Current results and the intermittent existing block/follow concurrency observation are recorded in [execution evidence](26-TEST-EXECUTION-REPORT.md).

## Implemented Phase 2 coverage

The unit suite validates approved/rejected LocalDB targets, exact application/test catalog names, explicit test opt-in, malformed strings, AttachDbFilename/User Instance rejection and newline boundaries. The SQL fixture creates only two internally named databases it owns, installs one through EF and one through generated SQL, and cleans up only those databases. It never resets SocialWorldDb.

Both SQL install paths run baseline/history/type checks, normalized-key insert/update/race checks, field boundaries, all six FK orphan/deletion checks, composite keys, named defaults and UTC behavior, account/membership rollback and actual Identity UserStore/RoleStore stale-update checks. Reruns preserve sentinel data, memberships, extra roles, stamps and history. Model/history drift checks pass; zero isolated databases remain after execution.

Run from SocialWorld_Backend after locked restore/build: `dotnet test SocialWorld.sln --no-build`. For separate local TRX evidence, use the project-specific commands in the execution report. SQL Server is required to prove these relational semantics; missing infrastructure must be reported rather than silently skipping cases. Rowversion is reserved for later mutable business entities; this baseline tests Identity ConcurrencyStamp.

## Implemented Phase 3 coverage

The API suite uses WebApplicationFactory with an isolated SQL database and synthetic test-only signing material. It covers real liveness/readiness behavior, runtime Identity options/model drift, signed-token issuer/audience/expiry/signature/algorithm/subject requirements, role policy, query-token rejection, sanitized 400/401/403/404/405/429/500 responses, correlation validation, CORS origins, fixed-window Retry-After, HTTPS redirect, Development OpenAPI/Swagger, Production route gating, invalid startup configuration and secret canaries across query/body/bearer/cookie/exception/log paths. Controllers loaded from the test assembly are never production routes.

| Layer | Tools | Meaningful evidence |
|---|---|---|
| Domain/use cases | xUnit | Invariants, validation, permissions, state transitions and boundary times |
| API | xUnit + WebApplicationFactory | Real middleware, ProblemDetails, authentication, authorization and HTTP contracts |
| Database | SQL Server integration fixtures | Keys, checks, FKs, collation, indexes, transactions, race handling and rowversion |
| Frontend | Vitest + React Testing Library | User interactions, labels/focus, form errors, loading/empty/error states, cache invalidation |
| Full journey | Playwright | Actual browser → API → SQL/storage workflow and session behavior |

Use separate uniquely named test databases with fictional accounts, never reset the user's SocialWorldDb as test setup. Environment credentials remain external. EF InMemory or SQLite cannot prove SQL Server semantics. TimeProvider makes expiry/lockout/story tests deterministic; storage/email boundaries support controlled failure simulation.

## Incremental acceptance matrix

Authentication: valid registration; normalized duplicate username/email; password mismatch; invalid login/lockout; reset/change/verify; token expiry/replay/revocation; CSRF; concurrent refresh and logout cache clearing.

Profiles/follows/privacy: owner-only edit; unsafe URLs/media; self/duplicate follows; concurrent approval; private account request state; bidirectional block effects; private API/search/media/events denied.

Content/interactions: valid multi-image post; corrupt/large upload; failure cleanup; own edit/delete/archive/restore; unauthorized edit; newest-first stable feed pagination; duplicate likes/saves; same-post replies; private saved lists.

Discovery/communication: bounded normalized search; public-only explore; notification recipient isolation/reconnect; nonmember/blocked messaging denied; duplicate client send IDs; read receipts membership; missed event recovery.

Stories/reels/moderation: 24-hour UTC boundary; viewer identity; protected media/ranges; invalid duration/codec; report-target integrity; moderator/admin privilege matrix; suspension revocation and audit integrity.

Every module adds positive, negative, boundary, authorization, integration and regression coverage. E2E waits for visible behavior/API responses, not arbitrary sleep. Test fixtures do not mirror implementation just to increase counts.

## Execution reporting

Record command, environment/version, selected scope, actual pass/fail counts, failures/fixes and not-run reasons in [execution report](26-TEST-EXECUTION-REPORT.md). Build results and planning checks are separate categories. Broaden testing only for a changed surface or unresolved concern.

Phase 20 adds threat/performance/accessibility reviews. Phase 21 runs full regression against a stable application; it does not defer the tests owed by earlier modules.

## Implemented Phase 10 coverage

`FeedPagingTests` covers precise UTC round trips, limits, malformed input, altered/wrong-purpose/cross-account cursors and limit consistency. `FeedApiTests` covers own/accepted-followed visibility, private approval, block directions, suspension/archive/delete state, SQL GUID timestamp ties, insertion and deletion between pages, live policy changes, lookahead boundaries, five service queries regardless of page size and the existing index keys on both install paths. The frontend tests exercise pagination/observer/fallback, retry without dropping loaded cards, refresh, account separation and bounded retention. The browser journey verifies real image uploads, both feed pages, protected images, mobile width and live unfollow refresh.

## Implemented Phase 11 coverage

`EngagementRulesTests` covers comment boundaries and collection/resource/viewer/limit-bound cursors. `EngagementApiTests` covers duplicate and concurrent post/comment likes and saves, private saved lists, same-post and one-level replies, owner-only edits/deletes, required/stale versions, four-edit contention with one winner, edit/delete races without resurrection, deleted/hidden parent tombstones, participant filtering, private-follow revocation, block/suspension/archive/delete access changes and SQL GUID paging ties. `EngagementSchemaTests` validates keys, composite parent FK, rowversion, body limits, UTC defaults, indexes and integrity rejection through both installation paths. Shared post projections retain the five-query feed regression.

The 13 interaction component tests cover real API calls, reply/edit/delete/like behavior, stale-draft retention, paging/retry with loaded rows preserved, private saved lists and unsave removal, read-only archives and plain-text markup rendering. The browser test verifies its account before reload, waits for persisted list rows rather than matching text still in inputs, and exercises reactions, replies, editing, parent deletion with a retained reply and save/unsave persistence. Use accessible role/name selectors and stable comment IDs when the text changes.

## Implemented Phase 12 coverage

Phase 12 adds 40 unit cases, 41 SQL/API integration cases, 17 frontend cases and a ninth browser journey. The final complete suites passed on 20 November 2026 with no failures or skipped tests; the final record is dated 23 November 2026. Actual commands, initial failures, corrections and final results are retained in the [execution report](26-TEST-EXECUTION-REPORT.md).

`HashtagRulesTests` exercises Unicode NFKC normalization, optional ASCII/compatibility hash prefixes, canonical case identity, display spelling, malformed surrogate rejection, normalized UTF-16 length boundaries and compatibility expansion. It covers astral letters and combining marks, first-character rules, caption token boundaries, caption/explicit-tag deduplication and the combined 30-tag limit. `SearchRulesTests` covers query normalization and whitespace, optional category-specific prefixes, literal pattern characters, control/format rejection, 2-80-unit limits and oversized raw input. Cursor tests verify precise UTC round trips, limit bounds, malformed/altered values, empty IDs and query/type/route/viewer/page-size binding.

The 33 `SearchApiTests` cases exercise real authenticated HTTP and SQL behavior: active-account requirements, safe field errors, exact minimal user DTOs, private-account identity discovery, both block directions and suspension filtering. Public post/tag tests exclude private content even for its owner or an accepted follower, omit archive/delete states, filter tag counts and return the same empty-page shape for unknown and inaccessible-only tags. Later cursor pages recheck current privacy, blocks, suspension and content state. Tests cover SQL GUID timestamp ties for all three result types, canonical Unicode tag cursor reuse, wrong-context cursor rejection, literal `%`, `_` and `[` searches, maximum query/tag lengths, tag-prefix relevance without a caption match, default/max page sizes and a constant bounded number of SQL reads.

The six `HashtagAssociationTests` cases prove canonical Unicode association reconciliation on create/edit, atomic caption/tag replacement under stale concurrent edits, and parallel creates sharing one tag despite different input order. They also verify complete-edit rejection when the combined tag limit is exceeded. Both EF and generated-SQL installation paths validate the binary normalized-name collation and filtered descending discovery index. The fixture installs complete schema histories before these tests, so migration dependency failures are setup failures that block the suite rather than skipped relational checks.

The two `PostProjectionRollbackTests` inject a one-shot failure in the real post-response SQL projection after write preparation. Response projection now runs before the transaction commits. A failed create must leave no post, media rows or newly introduced hashtag/association; a failed edit must preserve the original caption, tags, update timestamp, rowversion and media. The tests verify rollback for that known pre-commit failure. They do not prove that a transport or connection failure during commit has an unambiguous outcome. Create/edit requests are not automatically replayed; ambiguous commit outcomes require reconciliation rather than a blind retry.

The first Phase 12 focused SQL run failed during fixture setup because altering the indexed hashtag column's collation also required handling the dependent `CK_Hashtags_NormalizedName` check constraint. The migration was corrected to drop and recreate that check around the alteration while preserving data and the unique index. The original setup failure, corrected rerun and later full-suite results remain separate execution evidence; the initial failed attempt is not treated as passing coverage.

## Implemented Phase 14 coverage

Phase 14 adds notification kind/cursor unit cases, NotificationApiTests (auth, producers, privacy filtering, read/read-all/unread), schema baseline updates for the Notifications table, 2 frontend cases and an eleventh browser journey. The final complete suites passed on 23 November 2026. SignalR reconnect catch-up is covered by unread/list SQL authority rather than a dedicated hub integration harness in this phase.

## Implemented Phase 13 coverage

Phase 13 adds 5 unit cases, 9 SQL/API Explore integration cases, 2 frontend cases and a tenth browser journey. The final complete suites passed on 23 November 2026 with no failures or skipped tests. Actual commands, initial failures, corrections and final results are retained in the [execution report](26-TEST-EXECUTION-REPORT.md).

`ExploreRulesTests` covers score cursor encode/decode, invalid cursor rejection and documented popular/trend windows plus trend/suggestion caps. `ExploreApiTests` covers active-account authentication, safe limit/cursor validation, like-score ranking of public posts, exclusion of private/blocked/archived content, owner/follower privacy for Explore, first-page-only trends/suggestions and wrong-limit cursor rejection. Cases seed enough public posts and hashtag associations to remain visible among shared fixture data rather than assuming an empty database.

The Explore UI tests load popular posts, trends and suggestions from the mocked API, exercise refresh and show the empty public state. Vitest runs with file parallelism disabled and a 20-second timeout after parallel userEvent races under load. The browser journey creates a liked public post, verifies Explore posts/trends/suggestions, flips the author private and confirms removal after refresh, then checks narrow viewport width.

The 17 frontend cases cover search routing/category/query context, API arguments, validation, accessible loading/empty/error states, bounded pagination, refresh/retry with existing results retained, account-separated caches, plain-text post rendering and linked hashtag pages. Component tests mock the protected-media preview hook and verify its blob-image presentation; real download authorization remains SQL/API/browser coverage. The new Playwright journey uses verified fictional accounts and a real image post, finds a person, searches public posts, opens a Unicode hashtag page and checks its visible post count. It then makes the author private and refreshes discovery to verify that both the hashtag result and its posts disappear even though the viewer follows the author. The journey also checks mobile document width. The full nine-test browser suite passed on 20 November 2026; the run was completed and its passed result was confirmed before phase closure.
