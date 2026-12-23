# Authentication registration module

Status: **Complete**, 3 November 2026 (Asia/Calcutta). This report covers WBS 5.3 and stops before the registration form/UI, login and session workflows.

## Delivered behavior

- `RegistrationRequest` validates `displayName` (2–80), `username` (3–30 ASCII letters/numbers/underscore), `email` (valid address, maximum 256), `password` (12–128) and `confirmPassword` equality.
- `POST /api/auth/register` is anonymous and uses the configured Identity `UserManager<ApplicationUser>` store.
- Successful registration creates an unconfirmed, lockout-enabled account, assigns the seeded `User` role and returns `AccountSummary` with HTTP 201. Passwords, hashes and tokens are never returned.
- Invalid input returns HTTP 400 with field errors and a trace identifier before any account is written.
- Duplicate normalized username or email returns HTTP 409. A failed default-role assignment returns HTTP 500 and attempts to remove the newly created account.

## Implementation paths

- `src/SocialWorld.Api/Accounts/RegistrationModels.cs`
- `src/SocialWorld.Api/Accounts/AuthController.cs`
- `tests/SocialWorld.IntegrationTests/ApiFoundationTests.cs`

## Verification

- API project build: zero warnings/errors.
- Integration test project build: zero warnings/errors.
- Focused LocalDB run: `dotnet test tests/SocialWorld.IntegrationTests/SocialWorld.IntegrationTests.csproj --no-build --filter "FullyQualifiedName~Registration_" --logger "console;verbosity=minimal"` — **3 passed, 0 failed, 0 skipped**.
- The tests exercise real HTTP requests and SQL-backed Identity rows, role assignment, invalid-input no-write behavior and duplicate-email conflict behavior.

## Boundary

The next module is WBS 5.4 Registration form/UI. The existing frontend `/register` screen remains presentation-only until that module connects it to this endpoint. Login, JWT issuance, refresh rotation, CSRF, logout, recovery and email verification remain later approved tasks.
