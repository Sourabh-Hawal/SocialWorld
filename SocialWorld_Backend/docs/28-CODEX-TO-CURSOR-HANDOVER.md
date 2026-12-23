# SocialWorld Codex to Cursor handover

Date: 12 November 2026, Asia/Calcutta. This is the read-only handover snapshot. Phases 5–8 were completed after the handover; use [25-PROJECT-STATUS.md](25-PROJECT-STATUS.md) for the current phase. The inspected tree is `Practice/Practice1/SocialWorld_Backend` and `Practice/Practice1/SocialWorld_Frontend`. Canonical documentation remains `SocialWorld_Backend/docs`. Phase 9 — Posts and Media waits for `NEXT PHASE`.

The previous Codex workflow advanced one WBS task per `NEXT MODULE`. The user instruction advances one whole phase per `NEXT PHASE`. At the time of this snapshot, Phase 5 was the active phase and WBS 5.12-5.15 were still open. Those tasks were closed later the same day, and Phase 6 was completed after that. Do not resume Phase 5 or Phase 6 from this file.

## 1. Existing architecture

SocialWorld is a modular monolith.

| Layer | Project | Responsibility verified in source |
|---|---|---|
| Domain | `SocialWorld.Domain` | `SystemRoles` (`User`, `Moderator`, `Admin`) |
| Application | `SocialWorld.Application` | Database readiness and email-sender contracts |
| Infrastructure | `SocialWorld.Infrastructure` | EF Core SQL Server, Identity schema V1, `ApplicationUser`, `AuthSession`, `RefreshToken`, development mail sink |
| API | `SocialWorld.Api` | REST host, JWT bearer validation, auth endpoints, health, ProblemDetails, Serilog, CORS, rate limits |
| Tests | `SocialWorld.UnitTests`, `SocialWorld.IntegrationTests` | xUnit unit/security tests and LocalDB/API integration tests |
| Frontend | `SocialWorld_Frontend` | React 19.3.0, TypeScript, Vite, React Router, TanStack Query, Axios |

`SocialWorldDbContext` extends Identity with GUID user and role keys. It rejects an unexpected passkey entity, forces NO ACTION foreign keys, and maps `AuthSessions` and `RefreshTokens`. The API fallback authorization policy requires an authenticated JWT. Anonymous exceptions are explicit: liveness, readiness, OpenAPI in Development, and the public auth routes. SignalR is not registered. Social feature tables are not in the model.

Branding in active use is the static approved PNG at `SocialWorld_Frontend/public/branding/socialworld-approved-logo.png`, rendered by `SocialWorldLogo` without animation. Historical SVG variants remain under `public/branding/legacy-phase1`.

## 2. Actual technology versions

Versions below were read from project files on 12 November 2026. Nothing was upgraded or downgraded.

| Component | Pinned in the repository | Observed on this machine |
|---|---|---|
| .NET SDK | `global.json` requires 10.0.400 with roll-forward disabled | Only SDK 10.0.403 is installed. `dotnet` inside `SocialWorld_Backend` fails with SDK not found |
| ASP.NET Core runtime | net10.0 projects | Shared framework 10.0.14 is installed |
| C# | `Directory.Build.props` sets LangVersion 14.0, nullable, warnings as errors, lock-file restore | Unchanged |
| EF Core / Identity EF / design / dotnet-ef | 10.0.13 | Not re-resolved during handover |
| JWT bearer and OpenAPI packages | 10.0.13 | Unchanged |
| MVC Testing | 10.0.13 | Unchanged |
| Serilog.AspNetCore | 10.0.0 | Unchanged |
| Swashbuckle Swagger UI | 10.3.1 | Unchanged |
| xUnit / Test SDK / runner | 2.9.3 / 18.0.1 / 3.1.5 | Unchanged |
| React and React DOM | exactly 19.3.0 | Unchanged |
| TypeScript | 5.9.3 | Unchanged |
| Vite / Vitest | 7.3.7 / 4.1.12 | Unchanged |
| React Router | 7.18.4 | Unchanged |
| TanStack Query | 5.90.8 | Unchanged |
| Axios | 1.21.0 | Unchanged |
| Playwright | 1.56.1 | Unchanged |
| Testing Library React | 16.3.0 | Unchanged |
| Node | `engines` and `.nvmrc` require 24.22.1; npm at least 11.6.0 | System `node` is v16.20.2 / npm 8.19.4. Project-local Node v24.22.1 and npm 11.19.1 are present at `SocialWorld_Frontend/.tools/node-v24.22.1-win-x64` |
| SQL Server | EF SQL Server provider, compatibility level 160 for generated SQL | Live catalog was not re-queried. Prior records name `(localdb)\MSSQLLocalDB`, database `SocialWorldDb`, Windows authentication, and database compatibility 170 |

The default local connection uses Windows authentication and contains no password. Signing keys are not stored in `appsettings.json`; JWT validation requires `Jwt:SigningKey` from user secrets or the environment.

## 3. Completed development

### Phases 0 and 1 — requirements, architecture, branding

Planning evidence is present: requirements, architecture, API and security design, roadmap, WBS, decision log, branding rules, and the approved static logo plus preserved Phase 1 SVG assets. These phases are documentation and branding foundations. They do not need to be rebuilt.

### Phase 2 — SQL Server database foundation

Present and consistent in source:

- Solution projects for Domain, Infrastructure, and both test projects.
- Migration `20261016123309_InitialAccounts` and its model snapshot.
- Identity tables `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens`.
- GUID keys, 128-character login/token key components, unique normalized username, email, and role indexes, named checks and defaults, NO ACTION foreign keys.
- Deterministic User, Moderator, and Admin role seeds. No password or admin account seed.
- Idempotent and versioned SQL under `database/`, plus guarded reset and reference scripts.
- Data dictionary, ERD, and database script guide.

The last recorded Phase 2 execution is 26 October 2026: locked restore, zero-warning build, 25 unit tests, and 106 LocalDB integration tests. This handover did not re-run them.

### Phase 3 — backend foundation

Present in source:

- `SocialWorld.Application` and `SocialWorld.Api` in `SocialWorld.sln`.
- Guarded SQL configuration, read-only readiness, `/api/health/live`, and `/api/health/ready`.
- JWT bearer validation, `AdminOnly` and `Moderation` policies, exact-origin CORS, fixed-window rate limits, HTTPS redirection, HSTS outside Development, sanitized ProblemDetails, correlation IDs, Serilog redaction, and Development-only OpenAPI/Swagger.

The last recorded Phase 3 execution is 27 October 2026: 25 unit and 149 integration tests. This handover did not re-run them.

### Phase 4 — frontend foundation

Present in source:

- Vite, TypeScript, exact React 19.3.0, browser routing, TanStack Query, Axios client with an `/api` proxy to `https://localhost:7443`, error boundary, light/dark/system theme, responsive shell, and health screen.
- Vitest files `app.test.tsx` and `health.test.tsx`, plus Playwright `e2e/smoke.spec.ts`.

The last recorded Phase 4 execution is 29 October 2026: production build, 2 Vitest tests, lint, audit, and one Chromium smoke test. This handover did not re-run them.

### Phase 5.1 through 5.11 — authentication already in the tree

These WBS rows match the source and stay Complete.

| WBS | Verified behavior |
|---|---|
| 5.1 | Migration `20261030060025_AuthSessionsAndRefreshTokens` adds `AuthSessions` and hash-only `RefreshTokens`, with expiry checks, family/session indexes, replacement uniqueness, and row versions |
| 5.2 | Identity schema V1, unique email, ASCII username set, 12-character minimum, five failures, 15-minute lockout, confirmed-email default in Infrastructure |
| 5.3 | `POST /api/auth/register` creates an unconfirmed user, assigns `User`, returns a secret-free summary, and maps duplicates to 409 |
| 5.4 | `/register` submits to that API, with client bounds, field errors, and accessible status text |
| 5.5 | `POST /api/auth/login` uses Identity password checks and lockout, with a generic 401 |
| 5.6 | `/login` submits trimmed credentials through Axios with `withCredentials` |
| 5.7 | Five-minute HS256 access JWT (`sub`, `sid`, `jti`, role), 32-byte refresh secret stored as SHA-256, `__Host-sw_refresh`, CSRF double-submit, atomic rotation, and replay revocation. Rolling refresh is 7 days, capped by a 30-day absolute session |
| 5.8 | `POST /api/auth/logout` requires bearer, Origin, and CSRF, then revokes the session family and clears cookies |
| 5.9 | Forgot, reset, and change password. Reset and change revoke every active session. Mail goes to the development sink, default `%TEMP%\SocialWorld\mail` |
| 5.10 | Registration and resend verification mail, single-use `POST /api/auth/verify-email`. Development turns off the confirmed-email sign-in requirement at the host; other environments keep it on |
| 5.11 | Unit/security tests for request bounds, CSRF and cookie policy, JWT key length, exact CORS origins, lockout defaults, and the mail sink |

`AuthController` currently exposes `GET /api/auth/csrf` and `POST` routes for register, login, refresh, logout, forgot-password, reset-password, change-password, send-verification-email, and verify-email.

Integration source already contains registration, login, lockout, CSRF, refresh rotation, concurrent refresh, concurrent registration, logout, recovery, verification, and change-password cases. Those cases do not close WBS 5.12, because that task is the remaining sign-off suite and the session/role-freshness gaps below.

## 4. Pending development

This section is the handover-time backlog. Phases 5–8 were completed afterward. The current backlog starts at Phase 9 — Posts and Media.

Phases 6-22 were pending in the approved WBS at handover. Their numbering is unchanged.

Phase 5 is partially completed. Functional source for 5.1-5.11 stays in place. The unfinished phase work is:

| WBS | Remaining work |
|---|---|
| 5.12 | SQL/API integration sign-off, including session and role freshness, and a full LocalDB run that includes tests added after the older 162-test baseline |
| 5.13 | Browser session store, recovery and verification forms, protected routes, and React tests for those flows |
| 5.14 | Playwright authentication lifecycle against the real API |
| 5.15 | Reconcile stale auth documents with the code, then sign the phase off |

No profile, follow, privacy, post, feed, or later module should be started with the next authorization.

## 5. Database status

Authoritative schema changes are the two EF migrations. Matching SQL is in `database/02-full-schema.sql` and `database/migrations/`.

Installed-by-migration objects:

- Seven ASP.NET Identity tables and `__EFMigrationsHistory`.
- `AuthSessions`: user, created time, absolute expiry, revocation, row version, active lookup index.
- `RefreshTokens`: SHA-256 hash, family, session, expiry, use, revocation, replacement link, row version.

`ApplicationUser` adds `DisplayName`, `CreatedAtUtc`, and `IsSuspended` to Identity. Password hashes stay in the Identity password-hash column. Refresh tokens are not stored in raw form.

This handover did not open SQL Server, apply migrations, or run the reset script. The last written catalog check remains the Phase 2 and Phase 5.1 evidence in `26-TEST-EXECUTION-REPORT.md`. Preserve `SocialWorldDb` and any development rows.

## 6. API status

Implemented and anonymous, except where noted:

| Method | Path | Access |
|---|---|---|
| GET | `/api/health/live` | Anonymous |
| GET | `/api/health/ready` | Anonymous; 503 when SQL is unhealthy |
| GET | `/api/auth/csrf` | Anonymous, exact origin |
| POST | `/api/auth/register` | Anonymous |
| POST | `/api/auth/login` | Anonymous; Origin and CSRF when an Origin header is present. Success returns an access token and sets the refresh cookie |
| POST | `/api/auth/refresh` | Anonymous; refresh cookie, CSRF, exact origin |
| POST | `/api/auth/logout` | Bearer session, CSRF, exact origin |
| POST | `/api/auth/forgot-password` | Anonymous, exact origin, generic 202 |
| POST | `/api/auth/reset-password` | Anonymous, exact origin |
| POST | `/api/auth/change-password` | Bearer owner |
| POST | `/api/auth/send-verification-email` | Anonymous, exact origin, generic 202 |
| POST | `/api/auth/verify-email` | Anonymous, exact origin |

Every other API route is covered by the authenticated fallback policy. Logout and change-password are the only auth routes with `[Authorize]`.

Catalogue drift to fix in WBS 5.15:

- `22-API-ENDPOINT-CATALOGUE.md` still describes login as a token-free `LoginResult`. The controller returns `AuthResponse` with the access token, expiry, and account, and sets the refresh cookie.
- The same catalogue lists `GET /api/auth/me`. That action does not exist. Refresh already returns the account summary. Decide during Phase 5 sign-off whether a non-rotating current-account read is required, and update the catalogue to match the decision.
- `09-AUTHENTICATION-AUTHORIZATION.md` still says successful login is credential validation only and that JWT issuance is later work. The token service already runs inside login.

Bearer validation checks issuer, audience, signature, lifetime, and, when `sid` is present, the live session, user match, revocation, absolute expiry, and suspension. A signed token that omits `sid` currently returns from `OnTokenValidated` without that SQL check. Issued tokens include `sid`. WBS 5.12 should cover the missing-session claim. Role claims are copied at issuance and are not re-read from SQL on each request.

## 7. Frontend status

Working routes:

- `/` home shell, `/health`, and placeholder `/explore`, `/messages`, `/notifications`, `/profile`.
- `/login` and `/register` under `AuthLayout`.

`/login` and `/register` call the real API client. Registration reports the created account. Login fetches CSRF and posts credentials. The client enables cookies. The login success copy still says secure session setup will be connected later, and `loginAccount` types the body as `{ account }` only. The access token from `AuthResponse` is not kept in memory, is not attached as `Authorization`, and is not refreshed.

These approved Phase 5 screens and behaviors are absent:

- Forgot-password, reset-password, verify-email, and change-password pages. The login "Forgot password?" control sets a local notice and does not call the API.
- Routes `/reset-password` and `/verify-email`, which are the default links written into development mail.
- Logout control.
- Memory-only access-token store and single-flight refresh. The approved design forbids `localStorage` and `sessionStorage` for the access token.
- Protected React routes. Community placeholders are public.
- Reload bootstrap from the refresh cookie.

The Vite proxy targets the backend HTTPS port 7443 and allows a private development certificate. Theme and logo behavior should stay as implemented.

## 8. Authentication status

| Capability | Backend | Frontend | Tests in source |
|---|---|---|---|
| Registration | Implemented | Connected | API and component tests exist |
| Unique username and email | Identity and SQL constraints, API 409 | Server error mapping on the registration form | Duplicate email and concurrent email tests exist |
| Password validation | DTO length 12-128 and confirmation match. Identity complexity flags are left at framework defaults | Length and confirmation only | Unit bounds exist; browser rules do not mention the extra Identity defaults |
| Login | Implemented, and it issues the session | Calls the API and then discards session setup | API and component tests exist |
| Account lockout | Five failures, 15 minutes, generic 401 | Shown as the generic login error | API test exists |
| JWT, refresh, CSRF, rotation | Implemented | Cookie transport only; no bearer or refresh client | API tests exist, including one concurrent refresh case |
| Logout and revocation | Implemented | No UI or client | API test exists |
| Forgot, reset, change password | Implemented | No pages | API tests exist |
| Email verification | Implemented | No page | API tests exist |
| Protected APIs | Fallback policy plus explicit anonymous exceptions | No protected route guard | Foundation bearer tests exist |
| Token expiry | Five-minute access token, 30-second clock skew, server session expiry | No refresh scheduling | Needs the 5.12 pass |
| Error handling | ProblemDetails and validation problems | Login and registration only | Partial |

Development mail remains a file sink in every host environment. Replacing or disabling it for production stays a later security and deployment decision, as already recorded.

## 9. Testing gaps

This handover did not build or execute tests. Recorded evidence stays in `26-TEST-EXECUTION-REPORT.md`.

Last recorded backend evidence, 11 November 2026:

- Focused password-recovery, verification, and lockout gate: 8 passed, 0 failed, 0 skipped, on isolated LocalDB databases.
- Unit/security suite: 62 passed, 0 failed, 0 skipped.
- The 162-test full integration figure is the Phase 5.8 baseline. Later auth tests were added after that run, so it is not the current full-suite count.

Frontend source currently contains 6 Vitest cases: 4 authentication, 1 health, and 1 shell. Playwright contains one health smoke test. The last recorded frontend pass is the Phase 5.6 report of those 6 tests, plus build and lint. Recovery, session, protected-route, and browser lifecycle tests are not in the tree.

WBS 5.12 still needs a current full SQL/API run and the session/role gaps named above. WBS 5.13 and 5.14 still need the missing UI tests. Do not treat historical pass counts as a new execution.

## 10. Risks

| ID | Risk | Impact on continuation |
|---|---|---|
| R01 | System Node is v16.20.2. Project-local Node v24.22.1 and npm 11.19.1 exist under `SocialWorld_Frontend/.tools` | Use the project-local runtime for frontend build and tests |
| R02 | `git.exe` is available through Visual Studio, and no `.git` directory exists in the workspace, `Practice`, `Practice1`, or either SocialWorld project | There is no commit history and no uncommitted diff. Do not initialize or commit unless the user asks |
| R12 | `global.json` requires SDK 10.0.400 and disables roll-forward. The installed SDK is 10.0.403, so backend `dotnet` commands fail in this tree | Install 10.0.400, or explicitly reuse the 11 November temporary 10.0.403 verification exception. Leave the pin unchanged unless the user approves a pin change |
| R04 | Full integration count is stale relative to tests added after Phase 5.8 | WBS 5.12 must produce a new full-suite count |
| R09 | Login and registration talk to the API, while session, recovery, verification, and route protection do not | This is the main Phase 5 product gap |
| R10 | Some earlier runs could not see LocalDB from a restricted runner | SQL tests need normal Windows LocalDB access |
| R11 | `DevelopmentEmailSink` is registered for every environment | Keep it for local development and defer production provider work |
| SDK/runtime | Database compatibility was previously observed at 170 while EF emits SQL at compatibility 160 | Leave that behavior unchanged |

Existing R03, R05, R06, R07, and R08 in the project status remain applicable. R05's older statement that token issuance is still a later module is superseded: issuance exists, and the unfinished part is the browser session.

## 11. Remaining Phase 5 tasks

These steps were the handover-time plan. They were completed later the same day, and Phases 6–8 were completed after that. Do not repeat them. The current next phase is Phase 9 — Posts and Media.

Complete these without recreating 5.1-5.11:

1. Make backend commands runnable with the pinned SDK or an explicitly approved patch-SDK verification run.
2. Finish WBS 5.12. Cover missing `sid`, revoked and expired sessions, role freshness, and the races that are not already asserted. Re-run the full LocalDB integration suite and record the actual counts.
3. Finish WBS 5.13. Keep the access token in memory, send it on protected calls, refresh once through the cookie and CSRF bootstrap, and restore a session on reload. Add forgot, reset, verify, and change-password screens on the URLs the mail sink already emits. Add logout. Protect the signed-in shell. Align browser password checks with the Identity rules that actually reject passwords. Replace the login and registration copy that still describes session setup as future work.
4. Finish WBS 5.14. Add a Playwright lifecycle for register, verify, login, refresh, logout, and password recovery against the real API.
5. Finish WBS 5.15. Update the auth design, API catalogue, module reports, test report, WBS, status, and changelog so they describe the same behavior. Resolve the catalogued `/api/auth/me` row.

Preserve Identity schema V1, both migrations, existing SQL data, the static logo, and the exact React 19.3.0 pin.

## 12. Recommended implementation order

1. Read this handover, `25-PROJECT-STATUS.md`, and `21-WBS.md`.
2. Unblock the SDK so verification can run. Use project-local Node 24 for the frontend.
3. Add only the missing backend tests and fix defects those tests expose in the existing auth pipeline.
4. Extend the existing auth client and pages. Do not replace the registration and login forms.
5. Add Playwright coverage after the React session behavior exists.
6. Run backend build, frontend build, unit tests, integration tests, Vitest, and the auth Playwright spec. Record real results in `26-TEST-EXECUTION-REPORT.md`.
7. Update the stale auth documents and mark 5.12-5.15 complete only after those checks pass.
8. Stop. The next phase is Phase 6 — User Profiles, and it waits for `NEXT PHASE`.
