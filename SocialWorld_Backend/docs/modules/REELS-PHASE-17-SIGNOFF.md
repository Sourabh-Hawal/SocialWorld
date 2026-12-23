# Phase 17 Reels and videos sign-off

Phase 17 is implemented as of 27 November 2026 (Asia/Calcutta). WBS 17.1-17.6 are complete. Reels reuse the existing post ownership, caption, privacy, media and engagement model; `Post.Kind=Reel` distinguishes them from image posts.

The backend adds `ReelViews(PostId, ViewerId, ViewedAtUtc)` with a composite primary key, guarded serializable inserts and current ACL checks. `POST /api/reels` accepts one protected MP4 or WebM upload up to 50 MiB when bounded duration metadata is present between 1 and 60 seconds. `GET /api/reels`, `GET /api/reels/{id}` and `POST /api/reels/{id}/views` expose the list/detail/distinct-view contract. Existing likes, comments, saves and engagement endpoints operate on reels through the shared post row. `/api/media/{assetId}` now enables authenticated byte-range processing after resolving the live content policy.

The frontend adds `/reels` with an accessible player, caption composer, loading/error/empty states, view recording and the shared reaction/comment controls. Protected video bytes are fetched with the in-memory bearer token and object URLs are revoked on unmount. No static or signed public URL is introduced and no paid transcoding dependency is required.

Migration `20261127042412_Reels` is additive after `20261126063136_Stories`. The generated artifacts are `database/02-full-schema.sql` and `database/migrations/20261127042412_Reels.sql`. The target schema is 33 application tables plus history and 54 NO ACTION foreign keys; OpenAPI contains 57 paths.

| Check | Result |
|---|---|
| Backend API build | Pass, 0 warnings and 0 errors |
| Unit tests | 215 passed, including three reel codec/duration boundary tests |
| Frontend TypeScript | Pass |
| Frontend ESLint | Pass |
| Frontend Vite production build | Pass |
| Focused frontend reel UI tests | 2 passed |
| EF migration generation | Pass; `20261127042412_Reels` generated |
| EF apply / focused SQL and API tests | Blocked before fixture initialization by `(localdb)\\MSSQLLocalDB` error 50; no reset or destructive repair attempted |
| Focused Playwright reel journey | Pending the same LocalDB repair; full browser regression not repeated after final UI refinement |

Repair the LocalDB automatic instance and rerun the focused reel SQL/API/browser gates before the Phase 21 release gate. The next approved boundary is Phase 18 Reporting and moderation.
