# Requirements and traceability

Status: proposed product requirements; Phase 0 analysis completed. Source: [user brief](MASTER-DEVELOPMENT-BRIEF.md). Requirements are not implemented yet.

## Functional requirements and traceability

| ID | Module and required behavior | Phase | Database concepts | API group | Acceptance evidence |
|---|---|---|---|---|---|
| FR01 | Register; unique username/email; login/logout; rotating refresh tokens; forgotten/reset/change password; lockout; email verification architecture | 5 | Identity, RefreshTokens | auth | Real registration/login/recovery and security tests |
| FR02 | View/edit own profile, avatar upload/removal, display name, biography, website, optional location, joined date and counts | 6 | UserProfiles, UserSettings | profiles | Ownership tests, image validation and UI flow |
| FR03 | Follow/unfollow, follower/following lists, request/approve/reject | 7 | UserFollows, FollowRequests, UserSettings | follows | Self/duplicate prevention in SQL and API |
| FR04 | Public/private accounts; block/unblock; enforce visibility on every access path | 8 | UserSettings, UserBlocks | settings, blocks | Cross-user API/media/hub denial tests |
| FR05 | Create image/multiple-image post, caption, hashtags/user tags/location, view/edit/delete/archive/restore | 9 | Posts, PostMedia, Hashtags, PostHashtags, PostUserTags | posts | Validated upload, owner-only mutation, private media tests |
| FR06 | Own/followed users' newest-first feed; pagination and infinite scrolling; empty/loading/error states | 10 | Posts, UserFollows, UserBlocks | feed | Stable cursor ordering and visibility tests |
| FR07 | Like/unlike; comment CRUD and replies; comment likes; save/unsave; private saved list | 11 | PostLikes, Comments, CommentLikes, SavedPosts | posts, comments, saved | Duplicate/concurrency and ownership tests |
| FR08 | Normalize hashtags; search users/usernames/hashtags and allowed public posts; hashtag post pages | 12 | Hashtags, PostHashtags, Identity, Posts | search, hashtags | Privacy filtering and bounded search tests |
| FR09 | Discover public/popular posts, trending hashtags and suggested users | 13 | Posts, Hashtags, follows, blocks | explore | Documented deterministic ranking |
| FR10 | Persist follow/request/approval/like/comment/reply/mention/tag/message notifications; unread/read/all-read; real-time delivery | 14 | Notifications | notifications | Recipient isolation and reconnect catch-up |
| FR11 | One-to-one conversation, history, send/receive/read/unread; future group extensibility | 15 | Conversations, ConversationMembers, Messages, MessageReadReceipts | conversations, messages, hubs | Membership, blocking, duplicate send and reconnect tests |
| FR12 | Image/video stories, viewers, delete, 24-hour expiration | 16 | Stories, StoryMedia, StoryViews | stories | UTC boundary and private media tests |
| FR13 | Short videos/reels, captions, likes/comments/views/saves | 17 | Posts, PostMedia, ReelViews | reels | Bounded upload and documented codec limits |
| FR14 | Report user/post/comment with reason/description/status | 18 | Reports, ModerationActions | reports, moderation | Target integrity, detail confidentiality |
| FR15 | Authorized moderator/admin review, suspension/reactivation, removals and statistics | 19 | Identity roles, Reports, ModerationActions, AuditLogs | admin | Role/policy tests and audit trail |
| BR01 | User-approved static PNG logo with truthful SVG wrappers, consistent light/dark theme, accessible typography and reusable controls | 1, 4 | None | None | Assets and design review; application integration in Phase 4 onward |

## Non-functional requirements

| ID | Requirement | Target and verification |
|---|---|---|
| NFR01 | Exact stack | net10.0/C#14/EF10 SQL Server; React and React DOM exactly 19.3.0; SDK pin and lockfiles reviewed |
| NFR02 | Security | Identity hashing, short JWT, revocable refresh cookie, CSRF defense, rate limits, policy/ownership tests, no secrets in source/logs |
| NFR03 | Privacy | One application visibility policy covers query, media, search, notifications and SignalR delivery |
| NFR04 | Accessibility | WCAG 2.2 AA target; semantic controls, keyboard/focus, labels, contrast, reduced motion and 44px touch targets |
| NFR05 | Performance | Bounded collections, DTO projections, no N+1, indexed cursor queries; baseline measurements in Phase 20 |
| NFR06 | Maintainability | Domain independent of EF/Identity; thin API, feature-based React, clear dependency direction |
| NFR07 | Reliability | Transactional related writes, SQL constraints, concurrency checks, retries only for idempotent work |
| NFR08 | Local cost | No paid service required; licensing ledger; production costs assessed separately |
| NFR09 | Reproducibility | Pinned SDK/packages, npm ci, reviewed migrations, setup and test evidence |
| NFR10 | Observability | Serilog, ProblemDetails, trace identifiers and redaction |
| NFR11 | Portability | Windows first; configurable SQL instance/storage/ports; no machine-specific secrets |
| NFR12 | Documentation | Schema, SQL, ERD, APIs, module docs, WBS and status updated with each change |

## Business rules and workflows

Identity is the sole account source; no duplicate authentication user table. Username recommended 3–30 ASCII letters/digits/underscore, case-insensitive; email normalized and unique. Display names 1–80 characters. Proposed limits must be finalized with their module and enforced in both UI and API.

Registration → validation/uniqueness → Identity account → verification mail sink → login → access JWT and refresh cookie. Password recovery responds generically regardless of account existence.

Follow → self/duplicate/block checks → public account creates a relationship; private account creates a pending request → recipient approves transactionally. Blocking removes incompatible follows/requests and prevents new contact.

Post → authorization → validate/stage media → persist post/metadata → finalize storage → publish. Feed → caller identity → allowed users/posts → stable paginated projection. Direct messaging → membership and block policy → persist → signal eligible recipients. Report → verify visible target → store privately → authorized reviewer records action/audit.

## Roles

User, Moderator, Admin are distinct Identity roles; moderator powers are scoped to reports/content review. Only explicit admin policy authorizes account administration. Anonymous access is explicitly designated per endpoint, never inferred from frontend navigation.

## MVP and open questions

The [overview](01-PROJECT-OVERVIEW.md) defines MVP scope. The fixed phase order takes precedence over the brief's later suggestion to postpone privacy. Required privacy protection ships before posts.

| Question | Recommended default | Decision point |
|---|---|---|
| SQL Server instance/edition and SSMS installed? | Local Developer edition, Windows authentication, verify version/edition | Phase 2 |
| Email verification mandatory before posting? | Mandatory outside Development; optional development verification via local sink | Phase 5 |
| Username changes allowed? | Disallow initially; display names editable | Phase 6 |
| Visibility of private profiles? | Minimal public username/avatar; posts/counts only authorized viewers | Phase 8 |
| Upload bounds/codecs? | Images max 10 MiB/file, 10 images/post; initial videos max 50 MiB, 60 seconds, approved codec list | Phases 9/17 |
| Retention/deletion periods? | No automatic permanent deletion before documented policy and owner workflow | Phases 18/20 |
| Public hosting budget/audience? | Local development only now; decide during Phase 22 | Phase 22 |

Phase 7 introduces the minimal persisted UserSettings.IsPrivate flag for genuine private follow requests; Phase 8 adds privacy controls, preferences and blocking. Implemented 12 November 2026: the flag is switched by `PUT` and `DELETE /api/settings/me/private` and a checkbox on the profile screen, and a missing settings row means a public account.

These defaults are design proposals, not extra approvals required for this planning phase. Unanswered external infrastructure details are recorded as prerequisites rather than invented.
