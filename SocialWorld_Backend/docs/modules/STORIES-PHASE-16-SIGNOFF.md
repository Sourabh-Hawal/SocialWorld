# Phase 16 Stories sign-off

Phase 16 Stories is implemented as of 26 November 2026 (Asia/Calcutta). WBS 16.1-16.6 are complete. Stories are short-lived protected media records; every read checks the current account, privacy, block, suspension and UTC expiry state.

## Delivered behavior

- Migration `20261126063136_Stories` adds `Stories`, `StoryMedia` and `StoryViews` with UTC defaults, expiry/deletion checks, distinct-view composite key, reviewed indexes and NO ACTION foreign keys. It was applied additively to `SocialWorldDb`; no reset was used.
- `POST /api/stories` accepts one bounded JPEG, PNG, MP4 or WebM upload. Images are sanitized with the existing media boundary; video signatures are checked; staged files are finalized only after metadata persistence. `MediaAssets` storage remains outside `wwwroot`.
- `GET /api/stories` and `GET /api/stories/{id}` return only active, unexpired stories the caller can currently see. Private accounts require an accepted follow, and either-direction blocks and suspended accounts deny access.
- `DELETE /api/stories/{id}` is owner-only. `PUT /api/stories/{id}/views/me` is idempotent and derives the viewer from the bearer token. `GET /api/stories/{id}/viewers` is owner-only and uses a protected keyset cursor.
- `/api/media/{assetId}` now resolves story media through the same live ACL before opening a protected stream. Expiry reads fail at the exact `ExpiresAtUtc` boundary; `CleanupExpiredAsync` removes expired references and local files in bounded batches.
- `/stories` provides the responsive composer/viewer flow with 50 MiB client bounds, protected blob previews, expiry countdowns, mark-viewed state, owner deletion, viewer lists, and loading/error/empty states. Navigation and the home side card link to it.

## Database and API contract

The installed catalog has 11 migrations, 32 application tables plus `__EFMigrationsHistory`, and 52 NO ACTION foreign keys. The generated artifacts are `database/02-full-schema.sql` and `database/migrations/20261126063136_Stories.sql`. OpenAPI now exposes 54 paths, including the four story path groups and the protected media response types.

Story rows retain `CreatedAtUtc`, `ExpiresAtUtc` and an optional deletion timestamp. Story media references finalized `MediaAssets` by position; story views use `(StoryId, ViewerId)` as their primary key and update `ViewedAtUtc` on repeat views. Cursors are Data Protection-bound to resource, viewer and limit.

## Verification

| Check | Result |
|---|---|
| Backend/API build | Pass, 0 warnings and 0 errors |
| Unit tests | **212 passed**, 0 failed, 0 skipped |
| Focused Stories SQL/API suite | **9 passed** before the final blocked-viewer ACL tightening, covering EF and generated-SQL schema paths, exact expiry, privacy/block policy, protected media, distinct views and owner-only viewers; the post-tightening rerun was blocked by LocalDB error 50 |
| `dotnet ef migrations has-pending-model-changes` | No pending model changes |
| Live `sqlcmd` catalog | 11 migrations; 32 application tables plus history; 52 NO ACTION foreign keys; Stories, StoryMedia and StoryViews present |
| Frontend Vitest | **77 passed** in 14 files |
| Frontend TypeScript, ESLint and Vite build | Pass; existing third-party annotation/chunk-size warnings only |
| Stories Playwright scenario | **1 passed** against the real API and frontend; the complete browser suite remains pending LocalDB automatic-instance repair |

The full 338-test backend integration rerun was attempted twice after the focused gate. Both attempts failed during fixture database creation with LocalDB error 50 (`Cannot create an automatic instance`), before assertions ran. The existing `SocialWorldDb` remained intact and read-only catalog checks continued to work. Repair the `(localdb)\\MSSQLLocalDB` instance, then rerun the full integration and browser commands before the Phase 21 regression gate.

## Security and limitations

Ownership comes from the authenticated `sub` claim. Story media never becomes a static public URL; the frontend fetches protected bytes with the in-memory access token and revokes object URLs on unmount. Story video metadata is intentionally bounded to accepted MP4/WebM signatures; codec/duration inspection and range delivery remain Phase 17 work. A delayed cleanup sweep cannot expose an expired story because all reads enforce the UTC boundary.

Phase 17 Reels and videos is the next approved boundary. Stop here until the user starts the next phase.
