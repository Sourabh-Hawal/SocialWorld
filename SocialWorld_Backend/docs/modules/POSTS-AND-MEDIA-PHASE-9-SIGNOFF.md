# Posts and media phase sign-off

Phase 9 completion note, 18 November 2026.

## Scope

WBS 9.1-9.8 added the posts and media tables, multi-image staging and finalization, create/read/edit/delete/archive APIs with content ACL, real profile post counts, the composer/gallery/detail UI, and the tests and records for that work. Home feed ranking, likes, comments, and saves were not added.

## Behavior closed by this sign-off

- Migration `20261118123914_PostsAndMedia` adds `Posts`, `PostMedia`, `Hashtags`, `PostHashtags`, and `PostUserTags`. Existing profile, follow, and privacy tables are unchanged. New foreign keys use NO ACTION.
- Image posts only (`Kind = 0`). Create accepts 1 to 10 JPEG/PNG images up to 10 MiB each, optional caption/location/hashtags/user tags, stages then finalizes media under `posts/{owner}/{asset}` keys, and never exposes private bytes through public static URLs.
- `GET /api/posts/{id}` and `GET /api/users/{userId}/posts` apply ContentAccess: owner, public non-archived, accepted follower for private accounts, and bidirectional blocks hide content. Soft delete and archive/restore are owner-only. Caption edits require `If-Match`.
- `GET /api/media/{assetId}` serves finalized avatars or visible post images to authenticated viewers only.
- Profile `postCount` counts non-deleted, non-archived posts for unrestricted viewers.
- The profile page hosts the composer and owner gallery. Person pages show visible galleries. `/posts/:postId` supports owner edit, archive, restore, and delete.

## Verification

The commands and counts are in [the execution report](../26-TEST-EXECUTION-REPORT.md). The 18 November run passed 107 unit tests, 207 integration tests, 29 Vitest tests, lint, the frontend production build, and Playwright coverage including the posts journey. `SocialWorldDb` was not reset.

Phase 10 — Home Feed has not started.
