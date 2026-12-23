# Hashtags and search phase 12 sign off

Phase 12 completed on 23 November 2026, with sign-off based on checks executed on 20 November 2026, Asia/Calcutta. WBS 12.1-12.6 covers parsing/indexes, tag associations, bounded APIs, accessible UI, Unicode/privacy/query coverage and final records. This closure records existing verification; it does not imply a new test run.

## Hashtag identity and atomic post updates

Shared `HashtagRules` applies Unicode NFKC, removes one optional normalized leading `#`, and preserves that display spelling alongside an invariant-uppercase ordinal identity. Both spellings are bounded to 1-100 UTF-16 code units. Tags start with a Unicode letter, number or underscore and may continue with combining marks. Invalid characters, malformed UTF-16, duplicate hash prefixes and overlong candidates are rejected. Compatibility folding preserves accent distinctions.

Caption parsing extracts ASCII `#` tokens at Unicode word boundaries. Explicit tags and caption tags form one canonical, deduplicated association set with at most 30 distinct tags; the existing explicit-list bound also remains 30. Caption text is preserved rather than rewritten by normalization. Existing captions and associations are not backfilled. [ADR-020](../24-DECISION-LOG.md) records these choices and operating tradeoffs.

Post creation and edits persist tag associations with the post transaction. Edits lock the owned post row before checking its rowversion, then replace caption and associations together. Stale versions leave stored fields and links unchanged. Guarded canonical-tag insertion takes unique-key range locks in ordinal order, allowing concurrent equivalent spellings to reuse one tag without partial association updates. Response queries finish before commit; injected query failures verify rollback of a new post and preservation of an existing edit. Ambiguous commit transport errors are not automatically replayed. Existing ownership, protected-media and post validation rules remain in force.

## Schema and data preservation

Migration `20261120060338_HashtagDiscovery` changes `Hashtags.NormalizedName` to `Latin1_General_100_BIN2` while retaining its unique index. It drops and recreates the dependent nonblank check around the column alteration. Existing ASCII uppercase identities remain valid. The migration adds the filtered descending index `IX_Posts_Discovery_CreatedAtUtc_Id` for active, nonarchived posts, and reuses the reverse hashtag association and username prefix indexes.

The installed schema has eight migrations, 24 application tables plus migration history, and 35 NO ACTION foreign keys. This phase adds no tables or foreign keys and did not reset the database. EF and generated-SQL installation paths pass the SQL gate; the live catalog confirms the binary collation, descending index and restored trusted check. EF reports no pending model changes.

## API and privacy

`GET /api/search` accepts `q`, `type=users|hashtags|posts`, `limit` and `cursor`. Its typed response contains `type`, `query`, the selected result array, empty arrays for the other categories, and paging metadata. Search terms use NFKC, collapsed whitespace, an optional category prefix and a canonical 2-80 UTF-16 bound. Usernames and hashtags use prefix matching; display names and public captions support substring matching. `GET /api/hashtags/{name}/posts` returns the standard post page for an exact canonical tag. OpenAPI contains 42 paths; the [endpoint catalogue](../22-API-ENDPOINT-CATALOGUE.md) gives the contracts.

Both routes require an active authenticated caller. Posts, hashtag results and counts include only currently public, permitted, nondeleted, nonarchived content, with suspension and both block directions applied. Private posts remain excluded for owners and accepted followers. User search exposes basic private-account identity and its private flag, with private avatars suppressed. Unknown and private-only hashtag pages return the same empty collection.

All categories order newest first by creation UTC and SQL Server GUID. Limits default to 20 and accept 1-50. Opaque Data Protection cursors bind route/category, canonical query, caller and limit; invalid fields or cursor contexts receive safe 400 validation responses. Each request rechecks current policy, without a snapshot spanning multiple pages.

## Frontend behavior

The header and search page submit terms explicitly, with People, Hashtags and Public posts categories. Hashtag links in feed/detail open the public tag collection. Search cards reuse protected media and real post interactions. Loading, empty, error, retry, refresh, end and Load more states are implemented; page failures retain loaded rows. Query keys include the caller and submitted collection/query, and retention is bounded to ten pages. New queries and account changes cannot reuse another collection's visible rows. User text remains plain React text. Responsive controls, accessible names, centralized tokens and the approved static logo are preserved.

## Verification and boundaries

Verification on 20 November passed 175 unit, 299 SQL/API integration, 67 frontend and all nine Playwright tests. The full browser suite took about 2.3 minutes; its focused search journey passed in 23 seconds. Builds had zero warnings/errors, and TypeScript, ESLint, production build, live schema checks and model drift passed. The [execution report](../26-TEST-EXECUTION-REPORT.md) preserves commands, results and corrections, including the migration check-constraint dependency fix.

An initial SQL response-projection failure returned 500 after a post write. Moving response queries before commit and adding two injected-failure rollback tests fixed partial persistence. This does not establish a fix for transient SQL latency, which remains Phase 20 work.

SQL checks use real SQL Server/LocalDB and isolated fixture-owned databases, without SQLite substitution. Browser fixtures add fictional development accounts/posts. Production Data Protection keys must persist and be shared appropriately between hosts. Bounded result pages do not eliminate substring scans; production query plans, dataset/latency measurements and lock/load profiling remain Phase 20 work. Already downloaded content is not remotely retracted. The prior Phase 8 block/follow concurrency risk remains recorded.

## Continuation

Phase 12 is signed off; stop at this boundary. Only the next **NEXT PHASE** starts Phase 13 Explore, WBS 13.1-13.5, as one whole phase. Preserve existing data, authoritative migrations, required dependency versions and static branding.
