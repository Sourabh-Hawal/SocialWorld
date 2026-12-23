# Follow system phase sign-off

Phase 7 completion note, 12 November 2026.

## Scope

WBS 7.1-7.7 added follow storage, follow requests for private accounts, a minimal private-account flag, the follow and list APIs, the follow screens, and the tests and records for that work. Blocks, the full settings resource and screen, follow suggestions, username search, and follow notifications were not added.

## Behavior closed by this sign-off

- Migration `20261112091108_FollowSystem` creates `UserFollows`, `FollowRequests`, and `UserSettings`. It changes no existing table. All five new foreign keys use NO ACTION. `CK_UserFollows_NotSelf` and `CK_FollowRequests_NotSelf` reject self rows. `PK_UserFollows` and `UQ_FollowRequests_RequesterId_TargetId` reject duplicates.
- `FollowRequests` holds pending rows only. Approve, decline, cancel, and going public delete the row. It has no status, update time, or rowversion, which differs from the earlier dictionary proposal.
- `UserSettings` has only `IsPrivate`, `UpdatedAtUtc`, and `RowVersion`. An account without a row is public, and registration does not create one. Phase 8 adds the theme and other preferences.
- `PUT /api/follows/{userId}` is idempotent. It follows a public account, or files one request for a private account. Duplicate-key races count as success. Self is 400. An unknown or suspended target is 404.
- `DELETE /api/follows/{userId}` is idempotent and removes both the follow and any pending outgoing request.
- Follower, following, and incoming-request lists use an opaque keyset cursor and a limit from 1 to 50, list newest first, and exclude suspended accounts. A private account's lists are 404 except to the owner and approved followers.
- Only the recipient can approve or decline. Approval is a conditional delete plus a follow insert in one transaction, so concurrent approvals have one winner. Every other case is 404.
- `PUT` and `DELETE /api/settings/me/private` are the minimal switch. Going public approves pending requests from active accounts.
- `ProfileView` adds `isPrivate` and `relationship`. Follower and following counts are real and skip suspended accounts. The post count stays 0.
- The frontend adds `/people/:username` with Follow, Request sent and Cancel request, and Unfollow; `/people/:username/followers` and `/following` with Show more; a follow requests panel, a Private account checkbox, and a find-person-by-username form on the profile screen; and real counts in the home sidebar. Your own username redirects to `/profile`. The "People to know" sample card and the header search remain placeholders.

## Verification

The commands and counts are in [the execution report](../26-TEST-EXECUTION-REPORT.md). The 12 November run passed 92 unit tests, 190 integration tests, 23 Vitest tests, lint, the frontend production build, and 4 Playwright tests. `SocialWorldDb` was not reset.

Phase 8 — Privacy and Blocking was completed on 17 November 2026. See [the privacy sign-off](PRIVACY-BLOCKING-PHASE-8-SIGNOFF.md).
