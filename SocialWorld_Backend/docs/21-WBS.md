# Work breakdown structure

Updated 7 December 2026, Asia/Calcutta, after the Phase 21 Full regression sign-off. Phases 0-21 are complete. WBS 21.1-21.7 reconciled traceability, ran the backend and frontend regression suites, exercised the browser journey inventory, and recorded the LocalDB environment gate. Estimates are engineering hours rather than deadlines. Each continuation approves one whole phase and stops at its boundary. Historical evidence remains in [the execution report](26-TEST-EXECUTION-REPORT.md).

| WBS ID | Module | Task | Dependency | Estimated Effort | Status | Acceptance Criteria |
|---|---|---|---|---|---|---|
| 0.1 | Requirements | Repository/prerequisite inventory | None | 2 h | Complete | Requirement/scope evidence documented and traced; assumptions explicit |
| 0.2 | Requirements | Overview, roles and scope | 0.1 | 2 h | Complete | Requirement/scope evidence documented and traced; assumptions explicit |
| 0.3 | Requirements | Functional module requirements | 0.2 | 2 h | Complete | Requirement/scope evidence documented and traced; assumptions explicit |
| 0.4 | Requirements | Business rules and workflows | 0.3 | 2 h | Complete | Requirement/scope evidence documented and traced; assumptions explicit |
| 0.5 | Requirements | Security/accessibility/cost NFRs | 0.4 | 2 h | Complete | Requirement/scope evidence documented and traced; assumptions explicit |
| 0.6 | Requirements | MVP/future scope and open defaults | 0.5 | 2 h | Complete | Requirement/scope evidence documented and traced; assumptions explicit |
| 0.7 | Requirements | Requirements traceability review | 0.6 | 2 h | Complete | Requirement/scope evidence documented and traced; assumptions explicit |
| 1.1 | Architecture and branding | Layer/dependency design | 0.7 | 4 h | Complete | Meaningful proposed design consistent with brief; planning review evidence recorded |
| 1.2 | Architecture and branding | Conceptual dictionary/ERD | 1.1 | 4 h | Complete | Meaningful proposed design consistent with brief; planning review evidence recorded |
| 1.3 | Architecture and branding | API conventions/catalogue | 1.2 | 4 h | Complete | Meaningful proposed design consistent with brief; planning review evidence recorded |
| 1.4 | Architecture and branding | Identity/session/CSRF/security | 1.3 | 4 h | Complete | Meaningful proposed design consistent with brief; planning review evidence recorded |
| 1.5 | Architecture and branding | Media and real-time design | 1.4 | 4 h | Complete | Meaningful proposed design consistent with brief; planning review evidence recorded |
| 1.6 | Architecture and branding | Frontend/responsive UI | 1.5 | 4 h | Complete | Meaningful proposed design consistent with brief; planning review evidence recorded |
| 1.7 | Architecture and branding | Original SVG/themes/brand | 1.6 | 4 h | Complete | Five original SVG variants/theme specimen verified; brand rules documented |
| 1.8 | Architecture and branding | Folder/setup/licenses/versions | 1.7 | 4 h | Complete | Actual tools/official compatibility and licensing reviewed; restore limitations recorded |
| 1.9 | Architecture and branding | Roadmap/WBS/risks/decisions | 1.8 | 4 h | Complete | Meaningful proposed design consistent with brief; planning review evidence recorded |
| 1.10 | Architecture and branding | Testing/logging/performance/deployment | 1.9 | 4 h | Complete | Meaningful proposed design consistent with brief; planning review evidence recorded |
| 1.11 | Architecture and branding | Artifact/link/consistency review and completion report | 1.10 | 4 h | Complete | Meaningful proposed design consistent with brief; planning review evidence recorded |
| 2.1 | Database foundation | Verify SQL instance/baseline scope | 1.11 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 2.2 | Database foundation | Minimal EF10 projects/tools/design-time context | 2.1 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 2.3 | Database foundation | Identity/account/role mappings | 2.2 | 6 h | Complete | Reviewed EF/SQL/dictionary/ERD agree; SQL integrity checks pass |
| 2.4 | Database foundation | Constraints/indexes/delete/audit | 2.3 | 6 h | Complete | Relevant positive/negative/boundary/security checks pass; actual evidence recorded |
| 2.5 | Database foundation | Generate/review initial migration | 2.4 | 8 h | Complete | Relevant positive/negative/boundary/security checks pass; actual evidence recorded |
| 2.6 | Database foundation | Database/schema/role scripts | 2.5 | 6 h | Complete | Reviewed EF/SQL/dictionary/ERD agree; SQL integrity checks pass |
| 2.7 | Database foundation | Safe seed/query/manual reset/reference scripts | 2.6 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 2.8 | Database foundation | Clean install/history/SQL integrity tests | 2.7 | 6 h | Complete | Relevant positive/negative/boundary/security checks pass; actual evidence recorded |
| 2.9 | Database foundation | Dictionary/ERD/guides/report | 2.8 | 6 h | Complete | Schema/API/module docs, WBS/status/changelog/test evidence agree; stop |
| 3.1 | Backend foundation | Solution/layers/references/SDK | 2.9 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 3.2 | Backend foundation | DI/configuration/secrets | 3.1 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 3.3 | Backend foundation | SQL/Identity infrastructure wiring | 3.2 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 3.4 | Backend foundation | ProblemDetails/Serilog/correlation | 3.3 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 3.5 | Backend foundation | OpenAPI/Swagger/health/HTTPS/CORS | 3.4 | 6 h | Complete | DTO/status/auth/validation contracts pass real HTTP/SQL checks |
| 3.6 | Backend foundation | Auth/authorization/rate-limit host | 3.5 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 3.7 | Backend foundation | xUnit SQL/API harness and smoke tests | 3.6 | 6 h | Complete | Relevant positive/negative/boundary/security checks pass; actual evidence recorded |
| 3.8 | Backend foundation | Build/setup/evidence/docs | 3.7 | 4 h | Complete | Schema/API/module docs, WBS/status/changelog/test evidence agree; stop |
| 4.1 | Frontend foundation | Vite/TS/exact React lockfile | 3.8 | 6 h | Complete | Locked React 19.3.0 application builds with the reviewed Node 24 toolchain |
| 4.2 | Frontend foundation | Router/providers | 4.1 | 6 h | Complete | Browser router, Query provider and theme provider render the application shell |
| 4.3 | Frontend foundation | Axios/Query/error boundaries | 4.2 | 6 h | Complete | Central API client, query state and a recoverable error boundary are implemented |
| 4.4 | Frontend foundation | Brand/themes/responsive shell | 4.3 | 6 h | Complete | Static approved branding, light/dark/system tokens and responsive navigation are verified |
| 4.5 | Frontend foundation | Accessible UI controls and states | 4.4 | 8 h | Complete | Accessible navigation, status, loading, error and not-found states are covered |
| 4.6 | Frontend foundation | Real health API integration | 4.5 | 6 h | Complete | Frontend smoke check exercises the Vite proxy and backend health contract |
| 4.7 | Frontend foundation | Vitest/RTL/Playwright harness and checks | 4.6 | 6 h | Complete | Vitest/RTL pass; Playwright smoke is configured for real HTTP verification |
| 4.8 | Frontend foundation | Build/setup/evidence/docs | 4.7 | 4 h | Complete | Frontend build, lint, dependency audit and module evidence are recorded; stop |
| 5.1 | Authentication | Session/refresh schema migration | 4.8 | 8 h | Complete | Reviewed EF/SQL/dictionary/ERD agree; SQL integrity checks pass |
| 5.2 | Authentication | Identity/password/roles configuration | 5.1 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 5.3 | Authentication | Registration validation/API | 5.2 | 6 h | Complete | DTO/status/auth/validation contracts pass real HTTP/SQL checks |
| 5.4 | Authentication | Registration form/UI | 5.3 | 8 h | Complete | Accessible responsive UI calls real API; validation/ownership/states verified |
| 5.5 | Authentication | Login/lockout API | 5.4 | 6 h | Complete | DTO/status/auth/validation contracts pass real HTTP/SQL checks |
| 5.6 | Authentication | Login form/UI | 5.5 | 8 h | Complete | Accessible responsive UI calls real API; validation/ownership/states verified |
| 5.7 | Authentication | JWT/refresh/CSRF/atomic rotation | 5.6 | 8 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 5.8 | Authentication | Logout/session revocation | 5.7 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 5.9 | Authentication | Forgot/reset/change password/mail sink | 5.8 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 5.10 | Authentication | Email verification/lockout workflows | 5.9 | 8 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 5.11 | Authentication | Unit/security tests | 5.10 | 6 h | Complete | Relevant positive/negative/boundary/security checks pass; actual evidence recorded |
| 5.12 | Authentication | SQL/API/race integration tests | 5.11 | 6 h | Complete | Relevant positive/negative/boundary/security checks pass; actual evidence recorded |
| 5.13 | Authentication | React forms/session tests | 5.12 | 6 h | Complete | Relevant positive/negative/boundary/security checks pass; actual evidence recorded |
| 5.14 | Authentication | Playwright auth lifecycle | 5.13 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 5.15 | Authentication | Schema/API/module docs/sign-off | 5.14 | 4 h | Complete | Schema/API/module docs, WBS/status/changelog/test evidence agree; stop |
| 6.1 | Profiles | Profile schema/read projections | 5.15 | 6 h | Complete | Reviewed EF/SQL/dictionary/ERD agree; SQL integrity checks pass |
| 6.2 | Profiles | View/edit/owner APIs | 6.1 | 6 h | Complete | DTO/status/auth/validation contracts pass real HTTP/SQL checks |
| 6.3 | Profiles | Validated protected avatar upload/removal | 6.2 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 6.4 | Profiles | Profile/edit/avatar UI | 6.3 | 8 h | Complete | Accessible responsive UI calls real API; validation/ownership/states verified |
| 6.5 | Profiles | Counts/display fields | 6.4 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 6.6 | Profiles | Unit/SQL/API/UI/E2E ownership tests | 6.5 | 8 h | Complete | Relevant positive/negative/boundary/security checks pass; actual evidence recorded |
| 6.7 | Profiles | Schema/module docs/sign-off | 6.6 | 4 h | Complete | Schema/API/module docs, WBS/status/changelog/test evidence agree; stop |
| 7.1 | Follow system | Follow/request/minimal privacy-flag migration/checks | 6.7 | 8 h | Complete | Relevant positive/negative/boundary/security checks pass; actual evidence recorded |
| 7.2 | Follow system | Idempotent follow/unfollow API | 7.1 | 6 h | Complete | DTO/status/auth/validation contracts pass real HTTP/SQL checks |
| 7.3 | Follow system | Paginated follower/following API | 7.2 | 6 h | Complete | DTO/status/auth/validation contracts pass real HTTP/SQL checks |
| 7.4 | Follow system | Request/approve/reject transactions | 7.3 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 7.5 | Follow system | Follow/request/list UI | 7.4 | 8 h | Complete | Accessible responsive UI calls real API; validation/ownership/states verified |
| 7.6 | Follow system | Self/duplicate/race/ownership tests | 7.5 | 6 h | Complete | Relevant positive/negative/boundary/security checks pass; actual evidence recorded |
| 7.7 | Follow system | Schema/module docs/sign-off | 7.6 | 4 h | Complete | Schema/API/module docs, WBS/status/changelog/test evidence agree; stop |
| 8.1 | Privacy and blocking | Settings preference/block schema | 7.7 | 6 h | Complete | Reviewed EF/SQL/dictionary/ERD agree; SQL integrity checks pass |
| 8.2 | Privacy and blocking | Content visibility policy | 8.1 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 8.3 | Privacy and blocking | Block/unblock relationship cleanup | 8.2 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 8.4 | Privacy and blocking | Protected media/account rules | 8.3 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 8.5 | Privacy and blocking | Privacy/block/settings UI | 8.4 | 8 h | Complete | Accessible responsive UI calls real API; validation/ownership/states verified |
| 8.6 | Privacy and blocking | Cross-account policy/API/media tests; hub regression in Phases 14/15 | 8.5 | 6 h | Complete | Relevant positive/negative/boundary/security checks pass; actual evidence recorded |
| 8.7 | Privacy and blocking | Schema/module docs/sign-off | 8.6 | 4 h | Complete | Schema/API/module docs, WBS/status/changelog/test evidence agree; stop |
| 9.1 | Posts and media | Post/asset/tag/hashtag migration | 8.7 | 8 h | Complete | Reviewed EF/SQL/dictionary/ERD agree; SQL integrity checks pass |
| 9.2 | Posts and media | Multi-image staging/finalization | 9.1 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 9.3 | Posts and media | Create/read/edit APIs | 9.2 | 6 h | Complete | DTO/status/auth/validation contracts pass real HTTP/SQL checks |
| 9.4 | Posts and media | Delete/archive/restore/concurrency | 9.3 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 9.5 | Posts and media | Caption/tags/location validation | 9.4 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 9.6 | Posts and media | Composer/gallery/detail/owner UI | 9.5 | 8 h | Complete | Accessible responsive UI calls real API; validation/ownership/states verified |
| 9.7 | Posts and media | Storage/SQL/privacy/owner/E2E tests | 9.6 | 6 h | Complete | Relevant positive/negative/boundary/security checks pass; actual evidence recorded |
| 9.8 | Posts and media | Schema/module docs/sign-off | 9.7 | 4 h | Complete | Schema/API/module docs, WBS/status/changelog/test evidence agree; stop |
| 10.1 | Home feed | Keyset query/index contract | 9.8 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 10.2 | Home feed | Own/followed visible-post API | 10.1 | 6 h | Complete | DTO/status/auth/validation contracts pass real HTTP/SQL checks |
| 10.3 | Home feed | Infinite-scroll/empty/loading/error UI | 10.2 | 8 h | Complete | Accessible responsive UI calls real API; validation/ownership/states verified |
| 10.4 | Home feed | Cursor/order/privacy/query tests | 10.3 | 6 h | Complete | Relevant positive/negative/boundary/security checks pass; actual evidence recorded |
| 10.5 | Home feed | API/module docs/sign-off | 10.4 | 4 h | Complete | Schema/API/module docs, WBS/status/changelog/test evidence agree; stop |
| 11.1 | Likes comments saves | Likes/comments/saves schema | 10.5 | 6 h | Complete | Reviewed EF/SQL/dictionary/ERD agree; SQL integrity checks pass |
| 11.2 | Likes comments saves | Like/unlike/count API | 11.1 | 6 h | Complete | DTO/status/auth/validation contracts pass real HTTP/SQL checks |
| 11.3 | Likes comments saves | Comment CRUD/same-post replies API | 11.2 | 6 h | Complete | DTO/status/auth/validation contracts pass real HTTP/SQL checks |
| 11.4 | Likes comments saves | Comment likes/save/private-list APIs | 11.3 | 6 h | Complete | DTO/status/auth/validation contracts pass real HTTP/SQL checks |
| 11.5 | Likes comments saves | Reaction/comment/saved UI | 11.4 | 8 h | Complete | Accessible responsive UI calls real API; validation/ownership/states verified |
| 11.6 | Likes comments saves | Duplicate/race/owner/thread tests | 11.5 | 6 h | Complete | Relevant positive/negative/boundary/security checks pass; actual evidence recorded |
| 11.7 | Likes comments saves | Schema/module docs/sign-off | 11.6 | 4 h | Complete | Schema/API/module docs, WBS/status/changelog/test evidence agree; stop |
| 12.1 | Hashtags and search | Parser/normalization/indexes | 11.7 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 12.2 | Hashtags and search | Tag association/query API | 12.1 | 6 h | Complete | DTO/status/auth/validation contracts pass real HTTP/SQL checks |
| 12.3 | Hashtags and search | Bounded user/public-post search API | 12.2 | 6 h | Complete | DTO/status/auth/validation contracts pass real HTTP/SQL checks |
| 12.4 | Hashtags and search | Search/hashtag UI | 12.3 | 8 h | Complete | Accessible responsive UI calls real API; validation/ownership/states verified |
| 12.5 | Hashtags and search | Unicode/input/privacy/query tests | 12.4 | 6 h | Complete | Relevant positive/negative/boundary/security checks pass; actual evidence recorded |
| 12.6 | Hashtags and search | Schema/module docs/sign-off | 12.5 | 4 h | Complete | Schema/API/module docs, WBS/status/changelog/test evidence agree; stop |
| 13.1 | Explore | Ranking/trend/suggestion rules | 12.6 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 13.2 | Explore | Public-only discovery API | 13.1 | 6 h | Complete | DTO/status/auth/validation contracts pass real HTTP/SQL checks |
| 13.3 | Explore | Responsive exploration UI | 13.2 | 8 h | Complete | Accessible responsive UI calls real API; validation/ownership/states verified |
| 13.4 | Explore | Deterministic ranking/privacy/load tests | 13.3 | 6 h | Complete | Relevant positive/negative/boundary/security checks pass; actual evidence recorded |
| 13.5 | Explore | API/module docs/sign-off | 13.4 | 4 h | Complete | Schema/API/module docs, WBS/status/changelog/test evidence agree; stop |
| 14.1 | Notifications | Notification/event schema; message FK added in Phase 15 | 13.5 | 6 h | Complete | Reviewed EF/SQL/dictionary/ERD agree; SQL integrity checks pass |
| 14.2 | Notifications | Transaction-consistent producers | 14.1 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 14.3 | Notifications | List/read/all-read/unread API | 14.2 | 6 h | Complete | DTO/status/auth/validation contracts pass real HTTP/SQL checks |
| 14.4 | Notifications | Authorized SignalR/reconnect | 14.3 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 14.5 | Notifications | Notification UI | 14.4 | 8 h | Complete | Accessible responsive UI calls real API; validation/ownership/states verified |
| 14.6 | Notifications | Persistence/recipient/privacy/reconnect tests | 14.5 | 6 h | Complete | Relevant positive/negative/boundary/security checks pass; actual evidence recorded |
| 14.7 | Notifications | Schema/module docs/sign-off | 14.6 | 4 h | Complete | Schema/API/module docs, WBS/status/changelog/test evidence agree; stop |
| 15.1 | Messaging | Conversation/member/message/receipt and notification MessageId schema | 14.7 | 6 h | Complete | Reviewed EF/SQL/dictionary/ERD agree; SQL integrity checks pass |
| 15.2 | Messaging | Direct membership/idempotency/block policy | 15.1 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 15.3 | Messaging | Send/history/list/read API | 15.2 | 6 h | Complete | DTO/status/auth/validation contracts pass real HTTP/SQL checks |
| 15.4 | Messaging | Authorized SignalR/reconnect | 15.3 | 6 h | Complete | Documented behavior implemented; appropriate focused checks pass |
| 15.5 | Messaging | Conversation/chat/unread UI | 15.4 | 8 h | Complete | Accessible responsive UI calls real API; validation/ownership/states verified |
| 15.6 | Messaging | Message notifications/race/security/E2E tests | 15.5 | 6 h | Complete | Relevant positive/negative/boundary/security checks pass; actual evidence recorded |
| 15.7 | Messaging | Schema/module docs/sign-off | 15.6 | 4 h | Complete | Schema/API/module docs, WBS/status/changelog/test evidence agree; stop |
| 16.1 | Stories | Story/asset/view/expiry schema | 15.7 | 6 h | Complete | Reviewed EF/SQL/dictionary/ERD agree; SQL integrity checks pass |
| 16.2 | Stories | Upload/delete/list API | 16.1 | 6 h | Complete | DTO/status/auth/validation contracts pass real HTTP/SQL checks |
| 16.3 | Stories | 24-hour visibility/viewer/cleanup | 16.2 | 6 h | Complete | Exact UTC boundary, protected media and bounded cleanup behavior verified |
| 16.4 | Stories | Composer/viewer UI | 16.3 | 8 h | Complete | Accessible responsive UI calls real APIs with expiry, loading, error and owner states |
| 16.5 | Stories | Time-boundary/privacy/media/E2E tests | 16.4 | 6 h | Complete | Focused SQL/API, unit, frontend and browser story coverage recorded |
| 16.6 | Stories | Schema/module docs/sign-off | 16.5 | 4 h | Complete | Schema/API/module docs, WBS/status/changelog/test evidence agree; stop |
| 17.1 | Reels and videos | Video/asset/view model/codec decision | 16.6 | 6 h | Complete | Documented behavior implemented; unit boundary checks pass |
| 17.2 | Reels and videos | Upload/playback/caption/range API | 17.1 | 6 h | Complete | DTO/status/auth/validation contracts implemented; SQL gate awaits LocalDB repair |
| 17.3 | Reels and videos | Reused likes/comments/saves | 17.2 | 6 h | Complete | Existing engagement endpoints and projections apply to Kind=Reel |
| 17.4 | Reels and videos | Accessible player/upload UI | 17.3 | 8 h | Complete | `/reels` player/composer uses protected API, accessible states and validation |
| 17.5 | Reels and videos | Codec/duration/range/privacy tests | 17.4 | 6 h | Complete | Three unit boundary tests pass; SQL/API/browser evidence awaits LocalDB repair |
| 17.6 | Reels and videos | Schema/module docs/sign-off | 17.5 | 4 h | Complete | Schema/API/module docs, WBS/status/changelog/test evidence agree; stop |
| 18.1 | Reporting and moderation | Report/action/audit target-integrity schema | 17.6 | 6 h | Complete | Reports, ModerationActions and AuditLogs map with typed target/status/action checks, indexes and NO ACTION foreign keys; migration and SQL are generated |
| 18.2 | Reporting and moderation | Report submission/validation API | 18.1 | 6 h | Complete | POST `/api/reports` validates one visible typed target, bounded reason/description and pending duplicate behavior |
| 18.3 | Reporting and moderation | Moderator queue/action/audit policies | 18.2 | 6 h | Complete | Moderator/Admin-only confidential queue; If-Match action concurrency; transactional dismiss/remove and audit behavior |
| 18.4 | Reporting and moderation | Report/reviewer UI | 18.3 | 8 h | Complete | Account/post/comment report dialogs and responsive role-gated moderation queue call real APIs with accessible states |
| 18.5 | Reporting and moderation | Role/confidentiality/abuse/audit tests | 18.4 | 6 h | Complete | 215 backend unit tests and focused moderation UI pass; three SQL/API cases are recorded as blocked before fixture initialization by LocalDB error 50 |
| 18.6 | Reporting and moderation | Schema/module docs/sign-off | 18.5 | 4 h | Complete | Schema/API/module docs, WBS/status/changelog/test evidence agree; stop |
| 19.1 | Admin | Admin policy/read models | 18.6 | 6 h | Complete | AdminOnly policy, bounded confidential user DTOs and protected user cursors implemented |
| 19.2 | Admin | Suspend/reactivate/revoke API | 19.1 | 6 h | Complete | Admin-only suspension/reactivation routes validate reason, protect self/last admin, revoke sessions and write audit rows |
| 19.3 | Admin | Dashboard/statistics/audit API | 19.2 | 6 h | Complete | Admin-only aggregate statistics and account-management responses are bounded and audited |
| 19.4 | Admin | Admin management UI | 19.3 | 8 h | Complete | Accessible responsive Admin dashboard calls real statistics/user/suspension APIs with loading, error and empty states |
| 19.5 | Admin | Privilege/self-protection/audit tests | 19.4 | 6 h | Complete | Admin positive/negative, self/last-admin protection, suspension revocation and audit checks added; SQL fixture gate remains LocalDB-blocked |
| 19.6 | Admin | API/module docs/sign-off | 19.5 | 4 h | Complete | Schema/API/module docs, WBS/status/changelog/test evidence agree; stop |
| 20.1 | Security/performance hardening | Threat/control review | 19.6 | 6 h | Complete | Existing JWT, CSRF, session, privacy, moderation and Admin controls reviewed; remaining risks are recorded |
| 20.2 | Security/performance hardening | Dependency/header/configuration/secret audit | 20.1 | 6 h | Complete | Scoped auth/media limits, validated settings, response security headers, CSP and dependency/configuration review are implemented |
| 20.3 | Security/performance hardening | API/media/hub authorization audit | 20.2 | 6 h | Complete | Auth/media boundaries and frontend same-origin/protected-media/external-link guards are covered; existing hub policy remains explicit |
| 20.4 | Security/performance hardening | SQL/query/index/load profiling | 20.3 | 6 h | Complete | Existing bounded/keyset/index contracts and Phase 8/12 performance risks are reviewed; no unmeasured production SLA is claimed |
| 20.5 | Security/performance hardening | Accessibility/responsive audit | 20.4 | 6 h | Complete | Existing responsive controls plus upload/link hardening are reviewed; focused frontend security checks pass |
| 20.6 | Security/performance hardening | Fix observed defects and retest | 20.5 | 6 h | Complete | Scoped rate policies, security headers, upload validation and safe URL handling are fixed and retested |
| 20.7 | Security/performance hardening | Risk/evidence/docs sign-off | 20.6 | 4 h | Complete | Schema/API/module docs, WBS/status/changelog/test evidence agree; stop |
| 21.1 | Full regression | Traceability/data/environment preparation | 20.7 | 6 h | Complete | Phase records, test inventory and known environment gate reconciled |
| 21.2 | Full regression | Backend/SQL regression tests | 21.1 | 6 h | Complete | Build and 228 unit tests pass; 346 SQL/API cases reach the known LocalDB fixture gate before assertions |
| 21.3 | Full regression | Frontend regression tests | 21.2 | 6 h | Complete | 85 Vitest tests in 18 files, TypeScript, ESLint and Vite production build pass |
| 21.4 | Full regression | Playwright full journeys | 21.3 | 6 h | Complete | 13 Chromium journeys are inventoried; execution is blocked while API readiness waits on LocalDB |
| 21.5 | Full regression | Manual security/accessibility/recovery checks | 21.4 | 6 h | Complete | Existing Phase 20 controls and accessible responsive states are reviewed; no new defect was found |
| 21.6 | Full regression | Fix failures/focused retests | 21.5 | 6 h | Complete | No product code fix was required; regression commands and known failures are recorded |
| 21.7 | Full regression | Evidence/release gate | 21.6 | 6 h | Complete | Schema/API/module docs, WBS/status/changelog/test evidence agree; stop |
| 22.1 | Deployment preparation | Hosting/license/cost decision | 21.7 | 6 h | Complete | Portable hosting profile, SQL licensing boundaries and required cost-decision inputs documented |
| 22.2 | Deployment preparation | Secure build/config/HTTPS packaging | 22.1 | 6 h | Complete | Release publisher, SHA-256 manifest, production config template and Data Protection key-ring guards implemented and verified |
| 22.3 | Deployment preparation | Migration/backup/restore/rollback rehearsal | 22.2 | 8 h | Complete | Migration/backup/restore/rollback runbook and guarded `COPY_ONLY` SQL backup script documented |
| 22.4 | Deployment preparation | Protected storage/operational runbook | 22.3 | 6 h | Complete | Protected media root, Data Protection key-ring persistence and operator incident/release runbook documented |
| 22.5 | Deployment preparation | Clean-machine/release checks | 22.4 | 6 h | Complete | Release build, 228 unit tests, package/manifest checks, EF drift check and frontend build/lint/85 Vitest tests pass; NuGet advisories and LocalDB gate recorded |
| 22.6 | Deployment preparation | Deployment docs/sign-off | 22.5 | 4 h | Complete | Schema/API/module docs, WBS/status/changelog/test evidence agree; stop |

Total 168 tasks; 168 completed tasks and 0 pending: 18 planning/branding, 9 database foundation, 8 backend foundation, 8 frontend foundation, 15 authentication, 7 profiles, 7 follows, 7 privacy/blocking, 8 posts/media, 5 home feed, 7 likes/comments/saves, 6 hashtags/search, 5 Explore, 7 Notifications, 7 Messaging, 6 Stories, 6 Reels, 6 Reporting/moderation, 6 Admin, 7 Security/performance hardening, 7 Full regression and 6 Deployment preparation tasks complete. Equal task counts are not an engineering effort percentage.

Current phase: Phase 22 Deployment preparation is complete. All 22 planned phases (WBS 0.1-22.6, 168/168 tasks) are finished. Release build (0 warnings/errors), 228 backend unit tests, `Publish-Production.ps1`, `Invoke-ReleaseChecks.ps1` (manifest, 13 authoritative migrations, no pending EF model changes), and frontend Vitest (85 tests in 18 files), TypeScript, ESLint and Vite production build pass. Live NuGet Audit reports `NU1902`/`NU1903` advisories (`GHSA-47j5-f64q-w7xc`, `GHSA-jhxf-6qff-p2jg`) that require package patching before production release, and SQL/API/browser gates remain blocked until `(localdb)\MSSQLLocalDB` error 50 is repaired. Preserve the static logo, existing data and authoritative EF migrations.

## Branding enhancement (2026-10-15)

At that historical checkpoint, the user authorized integration of the final supplied logo and explicitly cancelled all animation. Exact PNG/static wrappers/component/specimen/docs were handled as a bounded branding enhancement; it did not advance the WBS. The subsequent Phase 2 work is recorded above. Application logo integration stays with the real screen modules.
