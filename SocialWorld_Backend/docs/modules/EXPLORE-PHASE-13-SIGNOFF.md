# Explore phase 13 sign off

Phase 13 completed on 23 November 2026, Asia/Calcutta. WBS 13.1-13.5 covers deterministic ranking/trend/suggestion rules, the public-only Explore API, responsive UI, ranking/privacy coverage and final records. Verification was executed the same day.

## Ranking and discovery rules

Popular posts use currently public discovery content created in the last 14 UTC days. Ranking is eligible like count descending, then `CreatedAtUtc` descending, then SQL Server GUID `Id` descending. Trending hashtags use public associations from the last 7 UTC days, ordered by post count descending then normalized name ascending, capped at 10. Suggested people are public accounts the caller does not follow or block, with at least one public discovery post in the popular window, ordered by that count then account creation then Id, capped at 10. Trends and suggestions are returned only on the first popular-posts page. [ADR-021](../24-DECISION-LOG.md) records these choices.

Private posts remain excluded even for the owner or an accepted follower. Deleted, archived, suspended and either-direction blocked content stays out of ranking, trends and suggestions. Public means absence of a private settings row, matching Phase 12 discovery. No schema migration was required.

## API

`GET /api/explore` requires an active authenticated caller. It accepts `cursor` and `limit` (default 20, maximum 50) and returns `ExplorePage`: popular `posts`, first-page `hashtags`/`suggestions`, `nextCursor` and `hasMore`. OpenAPI contains 43 paths; the [endpoint catalogue](../22-API-ENDPOINT-CATALOGUE.md) gives the contract.

Opaque Data Protection cursors bind Explore purpose, like score, creation time, post Id, viewer and limit. Invalid, altered, cross-account and wrong-limit cursors receive safe 400 validation responses. Each request rechecks current policy without a multi-page snapshot.

## Frontend

`/explore` renders popular public posts with protected media and real interactions, plus trending hashtags and people suggestions from the first page. Loading, empty, error, retry, refresh and infinite scroll states are implemented. Query keys include the caller; retention is bounded to ten pages. Responsive layout stacks the trends rail under posts on narrow viewports. Static branding and earlier social routes are preserved.

## Verification and boundaries

Verification on 23 November passed 180 unit, 308 SQL/API integration, 69 frontend and all ten Playwright tests. Builds had zero warnings/errors; TypeScript, ESLint, production build and EF model drift passed. The [execution report](../26-TEST-EXECUTION-REPORT.md) preserves commands, results and corrections.

Explore integration cases seed enough public posts/tags to remain visible among shared fixture data. Vitest runs sequentially with a 20-second timeout to avoid parallel userEvent races under load. Production Data Protection keys must persist and be shared appropriately. Bounded ranking does not replace Phase 20 query-plan or load profiling. Already downloaded content is not remotely retracted. The prior Phase 8 block/follow concurrency risk remains recorded.

## Continuation

Phase 13 is signed off; stop at this boundary. Only the next **NEXT PHASE** starts Phase 14 Notifications, WBS 14.1-14.7, as one whole phase. Preserve existing data, authoritative migrations, required dependency versions and static branding.
