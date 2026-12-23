# Authentication login/lockout API

Status: **Complete**, 5 November 2026 (Asia/Calcutta). This report covers the original WBS 5.5 credential check. Phase 5.7 later issued the access JWT and refresh cookie from the same login endpoint; the current contract is `AuthResponse`, not a token-free `LoginResult`. See [authentication](../09-AUTHENTICATION-AUTHORIZATION.md) and the [12 November sign-off](AUTHENTICATION-PHASE-5-SIGNOFF.md).

## Delivered behavior

- `LoginRequest` validates a required email and a 12–128-character password.
- `POST /api/auth/login` uses the configured Identity `SignInManager` password check with `lockoutOnFailure: true`.
- Confirmed, non-suspended and non-locked accounts can authenticate successfully and receive a secret-free `LoginResult` containing `AccountSummary`.
- Unknown, wrong, unconfirmed, suspended and locked credentials return the same generic 401 ProblemDetails response, preventing account-status enumeration.
- Identity's five-attempt/15-minute lockout policy is preserved. No JWT, cookie, `AuthSessions` or `RefreshTokens` state is issued at this boundary.
- Unexpected Identity-state failures return sanitized 500 ProblemDetails and never log credentials.

## Implementation paths

- `src/SocialWorld.Api/Accounts/LoginModels.cs`
- `src/SocialWorld.Api/Accounts/AuthController.cs`
- `src/SocialWorld.Infrastructure/DependencyInjection.cs`
- `tests/SocialWorld.IntegrationTests/ApiFoundationTests.cs`

## Verification

- API and integration test project build: zero warnings/errors.
- Focused LocalDB run: `dotnet test tests/SocialWorld.IntegrationTests/SocialWorld.IntegrationTests.csproj --no-build --filter "FullyQualifiedName~Login_" --logger "console;verbosity=minimal"` — **3 passed, 0 failed, 0 skipped**.
- Tests cover confirmed login success without session state, failed-password counting and fifth-attempt lockout, locked-account rejection, unconfirmed/unknown-account generic rejection and malformed input.

## Boundary

The next module is WBS 5.6 Login form/UI. JWT issuance, refresh rotation, CSRF, logout, recovery and email verification remain later approved tasks.
