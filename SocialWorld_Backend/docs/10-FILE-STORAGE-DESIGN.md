# File storage and media delivery

Status, 27 November 2026: Phases 6, 9, 16 and 17 use the local protected filesystem. The root comes from `Media:Root` and otherwise defaults to `%LOCALAPPDATA%\SocialWorld\media`. A root that is or contains `wwwroot` is rejected. Keys match `avatars/{32 hex}/{32 hex}`, `posts/{32 hex}/{32 hex}` or `stories/{32 hex}/{32 hex}` and are server-generated. JPEG and PNG uploads are sanitized without an imaging library and without re-encoding pixels. Reels reuse `posts/{owner}/{asset}` and store approved MP4/WebM duration metadata. `GET /api/media/{assetId}` resolves the current finalized avatar, post, story or reel through the live content ACL; finalized files support authenticated byte ranges.

IFileStorageService is an Application boundary implemented by LocalFileStorageService in Infrastructure. The root is configured through secrets/environment outside source, wwwroot and Git, for example an owner-selected directory under local application data. MediaAssets stores generated storage keys and validated metadata; UserProfiles, PostMedia and StoryMedia reference assets. Client paths or filenames never become filesystem paths.

## Upload workflow

Authenticate/authorize â†’ enforce configurable count/byte limits â†’ validate extension/MIME/signature â†’ decode and inspect image dimensions or approved video format/duration â†’ strip image EXIF/re-encode where practical â†’ generate server identifier â†’ stage file â†’ persist asset/parent metadata transactionally â†’ finalize storage â†’ return authorized metadata.

Bound pixel counts to prevent decompression bombs. Do not accept HTML/SVG as user-uploaded media initially. Branding SVGs are trusted repository assets, not user uploads. Never trust Content-Type alone. Image limits start as proposed 10 MiB/file and 10 images/post; video proposals are 50 MiB and 60 seconds, finalized per module and configurable.

Attaching MediaAssets requires caller ownership, finalized state and eligibility for the parent; guessed foreign IDs cannot be attached. Avatar delivery follows the minimal-public-profile rule for private accounts; posts, stories and reels retain the content ACL. Removal must not leave an unrestricted stale avatar URL.

SQL and filesystem operations require compensating recovery rather than a distributed transaction. Staged/finalized status, retries and reconciliation recover a failed finalization. Failed uploads remove their temporary files; a bounded orphan sweep checks SQL references before deleting approved stale files. Retention/permanent-deletion policy must exist before automatic purge.

## Protected reads

GET /api/media/{assetId} resolves the owning profile/post/story/reel and current ContentAccessPolicy before opening the file. Canonical resolved paths must remain within the configured root. Prevent symlinks/path traversal. Return validated Content-Type, nosniff, privacy-appropriate cache headers, size and supported range behavior.

Native img/video elements cannot automatically attach the in-memory JWT. Images, story videos and reels use bounded authenticated Blob fetches and temporary object URLs, revoked on unmount. The API also advertises byte ranges for clients that can attach authorization headers. A later request rechecks current privacy, block and suspension policy.

Private media never lives at an unrestricted static URL. Avatar visibility follows the documented minimal-profile rule; never grant access solely from possession of an asset GUID. Moderator access requires an explicit report-review policy.

## Verification and extension

Tests cover signature/type mismatch, invalid/corrupt input, oversize/pixel bombs, path containment, storage failure cleanup, private media denial and stale references. Future cloud adapters can replace the infrastructure implementation without changing Domain or UI contracts. No paid storage or transcoding service is needed for the initial local application.


