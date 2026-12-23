# Authentication logout/session revocation

Status: **Complete**, 5 November 2026 (Asia/Calcutta). This report covers WBS 5.8 and stops before password recovery, email verification and later account workflows.

## Delivered behavior

- Added protected `POST /api/auth/logout` with bearer-session, exact-Origin and CSRF double-submit validation.
- Revokes the current `AuthSession` and all refresh tokens for that session in one transaction.
- Clears the secure `__Host-sw_refresh` and `__Host-sw_csrf` cookies.
- Active-session validation rejects the access JWT immediately after logout, including requests that still hold the token in memory.
- Invalid authentication and CSRF failures return sanitized 401/403 ProblemDetails.

## Implementation paths

- `src/SocialWorld.Api/Accounts/AuthController.cs`
- `src/SocialWorld.Api/Accounts/AuthenticationTokenService.cs`
- `tests/SocialWorld.IntegrationTests/ApiFoundationTests.cs`

## Verification

- API and integration build: zero warnings/errors.
- Focused LocalDB run: **9 passed, 0 failed, 0 skipped**.
- Full LocalDB integration suite: **162 passed, 0 failed, 0 skipped**.
- Tests cover missing-CSRF rejection, cookie clearing, session/refresh-family revocation and denial of subsequent bearer requests.

## Boundary

The next module is WBS 5.9 Forgot/reset/change password/mail sink. Email verification and later account workflows remain approved future tasks.
