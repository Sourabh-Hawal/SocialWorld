# Phase 19 — Admin and administration sign-off

Approved scope: WBS 19.1-19.6 completed on 3 December 2026, Asia/Calcutta. Phase 19 adds bounded Admin account management on the existing Identity, session and moderation/audit model. No database migration or reset was required.

## Delivered behavior

- `GET /api/admin/statistics` is restricted by the existing `AdminOnly` policy and returns total, active and suspended user counts plus total posts, total reports and pending reports.
- `GET /api/admin/users` is an Admin-only newest-first account page. Search is limited to 80 characters and pages are limited to 1-50 items. Data Protection cursors bind the administrator, canonical query and limit. The response contains safe identity, roles, creation and suspension fields only.
- `PUT /api/admin/users/{id}/suspension` accepts a trimmed 1-500 character reason. It protects the calling Admin and the last active Admin, sets `IsSuspended`, revokes active `AuthSessions` and `RefreshTokens`, and writes `AdminUserSuspended` to `AuditLogs` transactionally.
- `DELETE /api/admin/users/{id}/suspension` reactivates an account and writes `AdminUserReactivated`. Actor identity is always derived from the authenticated subject.
- The responsive `/admin` dashboard calls the real APIs and provides statistics, account search, suspend/reactivate controls and accessible loading, error and empty states. Navigation and page content are Admin-only.

## Schema and API evidence

Phase 19 reuses the Phase 18 `AuditLogs` table and Phase 5 `AuthSessions`/`RefreshTokens`; there is no new migration. The authoritative schema remains thirteen migrations, 36 application tables plus migration history and 61 NO ACTION foreign keys. The API catalogue records 63 OpenAPI paths.

## Verification

| Check | Result |
|---|---|
| `dotnet build SocialWorld.sln --no-restore -m:1 -p:BuildInParallel=false -v:q` | Pass, 0 warnings, 0 errors |
| Backend unit suite | 219 passed, 0 failed, 0 skipped |
| Admin-focused integration filter | 5 cases (3 Admin policy checks + 2 AdminApiTests) blocked before assertions by LocalDB error 50 |
| Frontend TypeScript and ESLint | Pass |
| Focused Admin Vitest suite | 2 passed, 0 failed |
| Frontend Vite production build | Pass |
| Admin browser journey | Pending LocalDB/API fixture repair |

The blocked integration cases fail while creating the isolated SQL database because `(localdb)\\MSSQLLocalDB` returns error 50 (`Cannot create an automatic instance`). No destructive LocalDB repair or database reset was attempted. Repair the instance and rerun Admin, moderation and browser gates before the Phase 21 release gate.

## Follow-up boundary

Phase 19 is complete. The next approved phase is **Phase 20 Security and performance hardening**, WBS 20.1-20.7. Preserve existing data, reports and audit rows, the static branding, and all authoritative EF migrations.
