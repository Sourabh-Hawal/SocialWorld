# Likes, comments and saved posts phase 11 sign off

Phase 11 completed on 20 November 2026. WBS 11.1-11.7 were completed together: interaction schema, post likes and counts, comment CRUD and same-post replies, comment likes, private saved lists, accessible UI, concurrency/privacy coverage and the continuation records. Final verification passes 135 unit, 258 SQL/API integration, 50 frontend and 8 browser tests, with clean builds and lint.

## Schema and data preservation

Migration `20261119055207_LikesCommentsAndSaves` adds `PostLikes`, `Comments`, `CommentLikes` and `SavedPosts` to the existing `SocialWorldDb`. The generated idempotent installation script and incremental migration script agree with EF. No reset was performed. Seven installed migrations now define 24 application tables, plus migration history, and 35 NO ACTION foreign keys.

Composite association keys prevent duplicate likes and saves. Comments use a GUID key, UTC timestamps, an eight-byte SQL rowversion and `nvarchar(2000)` plain-text Body. The alternate key `(Id, PostId)` supports the parent FK `(ParentCommentId, PostId)`, which rejects cross-post replies. Checks reject active blank bodies and self-parenting. The API permits one reply level. [ADR-019](../24-DECISION-LOG.md) records the finalized 2000 UTF-16 code-unit bound, replacing the proposed 1000-character dictionary entry.

## API and authorization

The API supports post engagement summaries; like/unlike and liker lists; comment create, edit, delete and list; comment like/unlike; save/unsave; and caller-only `GET /api/saved`. The [endpoint catalogue](../22-API-ENDPOINT-CATALOGUE.md) records all routes and status contracts. OpenAPI now contains 40 paths.

Writes derive the caller from the bearer principal and require an active account and a currently writable post. Post visibility reuses existing private-account, accepted-follow, bidirectional-block, suspension, archive and deletion policy. Archived owners can read existing discussion but must restore the post before interacting. Comment edits/deletes belong only to their author; post ownership does not grant moderation rights. Edits require `If-Match`: missing is 428, stale/malformed is 412 and unavailable/non-owned comments are 404.

Association writes are idempotent under duplicate and concurrent requests. Serializable transactions hold visibility reads until commit. Guarded inserts use SQL update/range locks and composite keys. Comment update locks serialize edit/delete/like operations before conditional rowversion updates; concurrent stale edits receive 412 and deletion cannot resurrect a body. Only known rolled-back deadlocks are retried; exhausted contention returns 409. Ambiguous commits are not replayed.

Deleting a comment clears its stored body and preserves existing replies. Hidden or deleted parents appear as tombstones only when anchoring a visible reply. Tombstones suppress author identity, body, version and reaction state. Deleted leaves disappear. Participant suspension and blocks filter active counts and lists consistently.

Likes, comments and saves page newest first by their UTC timestamp and SQL Server GUID tie-breaker. Limits default to 20 and accept 1-50. Protected cursors bind the collection, resource, viewer and limit. Malformed or cross-context cursors are safe 400 responses. Saved ordering uses save time; the private list rechecks post ACLs and hides archives, including the owner's. Removing the caller's own save remains idempotent after content becomes unavailable.

Feed, detail and saved post projections include `engagement: { likeCount, commentCount, isLiked, isSaved }`. Shared post projection code retains bounded metadata batches. Existing feed query-count checks still prove five service reads for nonempty pages, independent of page size; this is not a production latency measurement.

## Frontend behavior

Feed and detail show real like/save controls, live counts and paginated liker lists. Detail supports plain-text comments, a single reply level, comment likes, author edits/deletes and unavailable-parent tombstones. Stale edit errors preserve the draft and direct the user to reload. Archived interactions are read-only. The Saved navigation opens the account's private collection; unsaving removes its card after the server confirms the change.

TanStack Query keys include the viewer and resource. Successful mutations refresh the affected reaction, comment and saved state. Loading, empty, error, retry, reload and Load more states are implemented. Page failures retain previously loaded rows. Comment/saved lists retain at most ten pages; liker lists retain five. Accessible names, pressed states, disabled pending actions, centralized tokens and responsive wrapping are preserved. The approved static logo is unchanged.

## Verification and boundaries

Final backend checks pass 135 unit and 258 real LocalDB integration tests, with zero failures/skips and a solution build with zero warnings/errors. Frontend component tests pass 50 cases; TypeScript, ESLint and the Vite production build pass. The complete Playwright suite passes all eight journeys in about 6.8 minutes, including authentication, interactions, feed, follows, posts, privacy, profile and smoke. The [execution report](../26-TEST-EXECUTION-REPORT.md) records initial failures/corrections and exact commands.

`EngagementRulesTests` adds 16 validation/cursor cases. `EngagementApiTests` adds 27 SQL/API cases covering duplicate/concurrent associations, rowversion winners, edit/delete contention, ownership, reply integrity, participant and post privacy changes, cursor contexts and timestamp ties. `EngagementSchemaTests` adds four cases across EF and generated-SQL installations. Thirteen new component tests cover interactions, paging/retry, saved removal, archived state, plain-text rendering and stale draft retention. The browser journey exercises real images, reactions, replies, edits, deletion tombstones and saved-list persistence.

SQL fixtures create and clean only isolated databases they own. Browser tests add fictional accounts/posts to the configured development database. Already downloaded content is not remotely retracted; subsequent requests recheck policy. Production Data Protection keys must be persisted/shared between hosts. Large-data query plans and lock/load profiling remain Phase 20 work. The intermittent existing Phase 8 block/follow 500 recorded in Phase 10 remains a Phase 20 risk; passing Phase 11 regression does not claim that defect was fixed.

## Continuation

Stop after Phase 11 verification and records are complete. The next **NEXT PHASE** starts Phase 12 Hashtags and search, WBS 12.1-12.6, completes that whole phase and stops. Preserve existing data, authoritative migrations, dependency versions and static branding.
