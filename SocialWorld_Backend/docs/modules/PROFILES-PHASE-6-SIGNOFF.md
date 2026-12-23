# User profiles phase sign-off

Phase 6 completion note, 12 November 2026.

## Scope

WBS 6.1-6.7 added profile storage, the owner profile API, avatar upload and removal, the profile screen, and the tests and records for that work. `UserSettings`, follows, and posts were not added. Post, follower, and following counts stay 0 until those tables exist.

## Behavior closed by this sign-off

- Migration `20261112083248_UserProfilesAndMediaAssets` creates `UserProfiles` and `MediaAssets`. The avatar foreign key is `(AvatarAssetId, UserId)` to `MediaAssets (Id, OwnerUserId)`. All foreign keys use NO ACTION.
- Registration creates an empty profile row after the User role is assigned. If that insert fails, the profile row is removed when present and then the user is removed.
- `GET /api/profiles/{username}` is public, hides email and secrets, and returns 404 for an unknown or suspended account. An anonymous read does not create a missing profile row. The signed-in owner read does, so the edit form has a version. There is no `GET /api/profiles/me`.
- `PATCH /api/profiles/me` requires the owner token and `If-Match`. A missing version is 428. A stale or invalid version is 412. The username cannot be changed. Display name stays on the account. Bio, location, and an `https` website without credentials are validated. An empty website is stored as null.
- Avatar upload accepts JPEG and PNG by magic bytes, strips JPEG metadata and PNG ancillary chunks, and rejects SVG, HTML, an edge above 4096, and more than 8,000,000 pixels. The maximum size is 10 MiB. Pixels are not re-encoded, so JPEG orientation is removed as metadata and the pixels are not rotated. A concurrent replacement has one winner. The loser receives 409.
- `GET /api/media/{assetId}` requires a bearer token and returns only the current finalized avatar of a non-suspended account. A removed or replaced avatar URL returns 404.
- The profile screen loads, edits, and replaces that avatar through the API. The home shell uses the signed-in display name and shows 0 posts, 0 following, and 0 followers. Explore, messages, and notifications stay placeholders.

## Verification

The commands and counts are in [the execution report](../26-TEST-EXECUTION-REPORT.md). The 12 November run passed 78 unit tests, 180 integration tests, 16 Vitest tests, the frontend production build, and 3 Playwright tests. `SocialWorldDb` was not reset.

Phase 7 — Follow System was completed later on 12 November 2026. It made the follower and following counts real and added `isPrivate` and `relationship` to `ProfileView`. See [the follow system sign-off](FOLLOW-SYSTEM-PHASE-7-SIGNOFF.md).
