# Authentication JWT/refresh/CSRF module

Status: **Complete**, 5 November 2026 (Asia/Calcutta). This report covers WBS 5.7 and stops before logout, recovery and email verification.

## Delivered behavior

- `AuthenticationTokenService` issues five-minute HS256 JWTs with `sub`, `sid`, `jti` and role claims.
- Login creates `AuthSessions` and a hash-only 32-byte refresh token atomically, returns the access token and sets a secure `__Host-sw_refresh` cookie with HttpOnly, Secure, SameSite=Strict and Path=/.
- `GET /api/auth/csrf` issues a random non-HttpOnly `__Host-sw_csrf` cookie and returns the matching token. Browser cookie flows require the exact configured Origin and `X-CSRF-Token`.
- `POST /api/auth/refresh` validates the cookie hash and active session, consumes the current token, inserts one successor in the same transaction and replaces the cookie. Replayed consumed tokens revoke the session and refresh family.
- Bearer validation checks the SQL session, expiry, suspension state and `sub`/session ownership. No token is stored in browser localStorage or sessionStorage.
- The frontend login client bootstraps CSRF before posting credentials; it does not persist access or refresh tokens in browser storage.

## Implementation paths

- `src/SocialWorld.Api/Accounts/AuthenticationTokenService.cs`
- `src/SocialWorld.Api/Accounts/TokenModels.cs`
- `src/SocialWorld.Api/Accounts/AuthController.cs`
- `src/SocialWorld.Api/Configuration/FoundationServices.cs`
- `../../SocialWorld_Frontend/src/features/auth/api.ts`
- `tests/SocialWorld.IntegrationTests/ApiFoundationTests.cs`

## Verification

- API and integration build: zero warnings/errors.
- Focused auth/session LocalDB run: **8 passed, 0 failed, 0 skipped**.
- Full LocalDB integration suite: **161 passed, 0 failed, 0 skipped**.
- Frontend regression: **6 tests passed**, production build passed and ESLint completed with no findings.

## Boundary

The next module is WBS 5.8 Logout/session revocation. Password recovery, email verification and later account workflows remain approved future tasks.
