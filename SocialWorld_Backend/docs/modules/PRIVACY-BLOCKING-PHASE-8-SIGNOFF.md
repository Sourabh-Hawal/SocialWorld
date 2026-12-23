# Privacy and blocking phase sign-off

Phase 8 completion note, 17 November 2026.

## Scope

WBS 8.1-8.7 added the settings theme column, the block table, settings and block APIs, profile and avatar hide rules, the settings and block screens, and the tests and records for that work. Posts, feeds, hubs, and notification preferences were not added. Hub regression stays for Phases 14 and 15.

## Behavior closed by this sign-off

- Migration `20261117074345_PrivacyAndBlocking` adds `UserSettings.Theme` and `UserBlocks`. Existing follow and profile tables are unchanged. Both new foreign keys use NO ACTION.
- Theme values are `system`, `light`, and `dark`. An account without a settings row is still public with the system theme.
- `GET` and `PATCH /api/settings/me` are the full settings resource with `If-Match`. The Phase 7 `PUT` and `DELETE /api/settings/me/private` routes remain.
- Blocking is idempotent, removes both-direction follows and requests, and does not restore them on unblock.
- Profiles, follow lists, follow writes, and avatar reads respect blocks. The viewer's own block is visible as `relationship: "blocked"` with a restricted projection; being blocked is a 404.
- The frontend `/settings` page edits privacy and theme and lists blocked accounts. The person page can Block and Unblock. The signed-in theme is applied after restore.

## Verification

The commands and counts are in [the execution report](../26-TEST-EXECUTION-REPORT.md). The 17 November run passed 102 unit tests, 200 integration tests, 28 Vitest tests, lint, the frontend production build, and 5 Playwright tests. `SocialWorldDb` was not reset.

Phase 9 — Posts and Media has not started.
