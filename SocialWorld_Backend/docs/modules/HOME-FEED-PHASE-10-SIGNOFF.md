# Home feed phase 10 sign off

Phase 10 completed on 19 November 2026. Final checks passed 119 unit, 227 integration, 37 frontend and 7 browser tests, plus a clean solution build, frontend build and lint.

Phase 10 covers WBS 10.1-10.5: the query and index contract, authenticated feed API, infinite scrolling UI, ordering and privacy tests, and the API and continuation records.

## API and query behavior

`GET /api/feed?limit=20` returns `{ items, nextCursor, hasMore }` using the existing `PostView` contract. The caller sees their own and accepted-followed authors' posts. Pending requests, unrelated public accounts, bidirectional blocks, suspended authors, deleted posts and archives are excluded before pagination. Archived posts are excluded for their owner too. Tagged accounts that are blocked or suspended are omitted, and only finalized media metadata is returned through protected `/api/media` URLs.

Ordering is `CreatedAtUtc DESC, Id DESC`, with SQL Server GUID comparison for timestamp ties. The SQL query takes at most `limit + 1` rows; `limit` defaults to 20 and must be 1-50. The extra row determines whether another page exists. The authenticated Data Protection cursor contains the last returned timestamp and ID and is bound to the caller and limit. Invalid, altered, oversized, wrong-purpose, cross-account and changed-limit cursors return 400. Clients restart without a cursor.

The service uses five SQL reads for a nonempty page and two for an empty page, plus the existing authentication reads. Post metadata is fetched in three batches instead of per-post queries. Tests verify TOP/order without OFFSET and the same query count at limits 1 and 50. The existing `(UserId ASC, CreatedAtUtc DESC, Id DESC)` post index and relationship indexes are reused; both schema installation paths verify the post index keys. No migration or application database reset is required.

## Frontend behavior

The home screen calls the real API through Axios and TanStack Query. The demo posts, simulated text publishing, fake reactions and story/suggestion controls have been replaced with the established image composer and real post cards. Cards show the author, timestamp, location, photos, caption, hashtags and permitted tags, with profile and detail links.

IntersectionObserver loads subsequent pages. A keyboard-accessible Load more control works without observer support. Loading, empty, initial error, page error with retained posts, retry, refresh and end-of-feed states are covered. A page failure retries its cursor; Refresh feed restarts pagination. Feeds are keyed by account, inactive caches are discarded, and at most ten pages (200 posts) are retained. Existing authenticated blob downloads and cleanup are reused. The mobile header wraps its controls to prevent horizontal overflow.

## Verification and operating boundaries

Actual command outcomes and any failed initial attempts are recorded in the [execution report](../26-TEST-EXECUTION-REPORT.md). New tests are `FeedPagingTests`, `FeedApiTests`, `feed.test.tsx`, and `feed.spec.ts`. The browser journey uploads 21 real images, follows the author, verifies protected images and both pages, checks a 390-pixel viewport, then unfollows and refreshes to an empty feed.

Visibility is checked per request rather than held as a snapshot across pages. Already downloaded content is not remotely retracted. Subsequent feed/media requests and refreshes apply current policy. Data Protection keys must persist and be shared between API hosts in deployment. Latency, large-following execution plans and load profiling remain Phase 20 work; the query-count test is not a production performance claim.

The existing block/follow concurrency test returned 500 once during the expanded regression and passed its isolated rerun. Preserve this intermittent regression in the risk record; no Phase 8 behavior was changed as part of the feed work.

## Continuation

Stop at the Phase 10 boundary. The next approved continuation is **NEXT PHASE**, which starts Phase 11 Likes comments and saves. The database, earlier phases and approved static branding remain intact.
