# Performance and scalability

Status: design targets; no measured performance claims.

Start with one API host and SQL Server, DTO projections, asynchronous cancellation-aware queries and bounded media work. Use AsNoTracking for read-only projections, avoid N+1 relationship loading and never materialize unlimited posts/comments/messages.

Feed/messages/notifications/comments use keyset cursors ordered by timestamp plus GUID tie-breaker. Default page 20, max 50. Phase 12 search and hashtag lists also use keysets, with protected collection/query/viewer/limit context. Phase 13 Explore uses a like-score plus CreatedAtUtc/Id keyset for popular posts; trends and suggestions are first-page aggregates capped at 10. Later small admin screens may use bounded offsets. Cursor contracts reject malformed values.

Add indexes matching actual query shapes: author+post order, reverse follow relationship, post comments, recipient unread notifications, canonical conversation pairs, active memberships, conversation messages, read receipts and normalized hashtag uniqueness. Review SQL execution plans before adding speculative indexes. Unique associations protect concurrent follows/likes/saves/message retries. Rowversion prevents silent overwrites.

Frontend Query caches paginated server state and invalidates only affected resources; media thumbnails use dimensions to reduce layout shift. Lazy-load below-fold content, release blob URLs and bound retained infinite pages. Respect reduced motion. No AI recommendations, Redis or search infrastructure is required initially.

Initial profiling target is useful interactive latency on a documented local test dataset, not an invented production SLA. In Phase 20 record dataset size, hardware, warm/cold behavior, p50/p95 API latency, SQL queries per request, payload size, upload limits and concurrent request load. Set numerical budgets from measured results and user requirements.

Scale only when evidence warrants it: pagination/query/index improvement before caches; storage adapter replacement before major domain changes; persistent events before any real-time fanout expansion. Production capacity/cost planning belongs to Phase 22.

## Phase 15 messaging queries

Conversation lists order by `UpdatedAtUtc DESC, Id DESC`; message history orders by `CreatedAtUtc DESC, Id DESC` and uses `IX_Messages_ConversationId_CreatedAtUtc_Id`. `UQ_Conversations_DirectPairKey` prevents duplicate direct pairs, while `UQ_Messages_SenderId_ClientMessageId` makes retry idempotency a database invariant. Read/unread projections are bounded to the current conversation and viewer; notification writes remain in the message transaction. SignalR is a post-commit hint, so reconnects use the same keyset history and unread query. This is a correctness and bounded-query design target; representative plans, lock waits and load numbers remain Phase 20 work.

## Phase 16 stories queries

Story feeds use `IX_Stories_ExpiresAtUtc_CreatedAtUtc_Id` for bounded expiry filtering and newest-first keysets, with `IX_Stories_UserId_CreatedAtUtc_Id` supporting owner history. Story media lookup uses the FK index on `AssetId`; viewer pages use `IX_StoryViews_ViewerId_ViewedAtUtc_StoryId`. `(StoryId, ViewerId)` is both the distinct-view invariant and the idempotency gate for repeat views. Every query still reapplies current privacy, block, suspension, deletion and exact UTC expiry predicates; indexes do not encode the full ACL. The expiry sweep takes at most 100 rows per invocation and removes filesystem objects after the SQL commit. Production schedule, plan cost and media throughput remain Phase 20 measurements.

## Phase 10 feed implementation

The feed reuses `IX_Posts_UserId_CreatedAtUtc` on `(UserId ASC, CreatedAtUtc DESC, Id DESC)`, the caller-leading `UserFollows` primary key, and the existing block indexes. Tests inspect the post index keys and directions on both EF-migration and generated-SQL installations. No additional schema or index migration is introduced.

The feed service executes five read commands for a nonempty page: active-account check, bounded scalar post selection with lookahead, and three batch projections for media, hashtags and user tags. Empty pages need two. Authentication queries are additional. The SQL regression compares page sizes 1 and 50 and confirms the same five-command count and a server-side TOP/order without OFFSET. This verifies query count and pagination shape, not a production latency or scan-cost target. Following many authors can still require a candidate sort; representative execution-plan and load profiling remain in Phase 20.

The React feed retains at most ten pages (200 posts at the UI limit of 20), discards inactive feed caches, and keys queries by account. Blob URLs are revoked when media unmounts; images use lazy decoding/loading. Refresh restarts at the newest page. The oldest retained page is discarded as scrolling continues beyond ten pages.

## Phase 11 interaction queries

PostProjection is shared by detail, home feed and saved reads. Engagement aggregates are SQL subqueries within the bounded root projection; no per-post reaction HTTP requests are needed when the server-provided engagement state is fresh. The home feed still uses five service reads, including the active-account check. Liker/comment/saved pages have resource-bound keyset cursors and limits 1-50. Comment, liker and saved-order indexes are created with the migration. UI caches are account-scoped and bounded to ten comment/saved pages or five liker pages. Actual production latency and lock contention targets remain Phase 20 profiling work.

## Phase 12 discovery queries

Discovery reuses UQ_Hashtags_NormalizedName and IX_PostHashtags_HashtagId_PostId for canonical prefix/exact tag lookup and post associations. NormalizedName uses Latin1_General_100_BIN2 so the SQL unique identity agrees with the shared ordinal NFKC/invariant-uppercase rules. Migration 20261120060338_HashtagDiscovery adds IX_Posts_Discovery_CreatedAtUtc_Id on (CreatedAtUtc DESC, Id DESC), filtered to [DeletedAtUtc] IS NULL AND [ArchivedAtUtc] IS NULL. Public-account, suspension and block predicates still apply separately; the index does not encode every visibility rule.

Username prefix search reuses the existing normalized-username unique index. Display-name and caption Contains predicates use an explicit case-insensitive, accent-sensitive supplementary-character collation and can scan candidates; OR-combined username/display or caption/tag predicates may also prevent a simple seek. No speculative display-name/user index or external full-text service is added. Query/page bounds limit returned rows, not the work required to find them. Representative data, actual execution plans, substring costs and large-tag fanout remain Phase 20 profiling requirements.

Search input is normalized and bounded to 2-80 UTF-16 code units; exact hashtag routes use the shared 1-100 bound. Every collection returns a default of 20 and maximum of 50 rows using newest-first timestamp/GUID keysets. Protected cursors include normalized query, search type or hashtag collection, viewer and limit, preventing reuse across changed filters or accounts. Post results use the shared bounded PostProjection and batch metadata reads rather than per-post requests. Current post/tag discovery is public-only, including when the viewer owns or follows a private author; current access rules are reapplied on each page. This is not a multi-request snapshot or a measured production latency claim.

Explore popular ranking correlates like counts over a 14-day public window and pages with a score/time/id keyset. Trend and suggestion aggregates run only on the first page and are capped at 10 rows each. Bounded result sizes do not prove production scan or join cost for like-count ranking; representative plans and load profiling remain Phase 20 work.

Post caption/tag edits acquire an update lock, verify rowversion before association changes and commit one transaction. Canonical hashtag inserts take guarded unique-key locks in ordinal order. These rules protect correctness under concurrent creates/edits; production lock waits, throughput and contention still need Phase 20 measurement.

## Phase 17 reel delivery

Reel lists reuse the existing newest-first Post keyset and filtered visibility query. Distinct views use the composite ReelViews key and guarded insert, avoiding an unbounded event log. Media bytes remain on the protected filesystem; authenticated range responses avoid loading a full video into SQL while every range request rechecks the live content ACL. Codec/duration parsing is bounded in memory by the configured 50 MiB upload limit. Production transcoding, CDN and abuse-rate profiling remain later hardening work.
