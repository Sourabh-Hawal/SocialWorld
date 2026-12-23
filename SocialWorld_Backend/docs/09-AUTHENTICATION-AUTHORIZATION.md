# Authentication and authorization

Status, 12 November 2026: Phase 5 authentication is complete. The installed Identity schema, `AuthSessions`, and `RefreshTokens` remain in place. Registration, login, refresh, logout, password recovery, email verification, and `GET /api/auth/me` are implemented, and the React app keeps the access token in memory. ASP.NET Core Identity manages accounts, hashing, lockout, roles, and email/password tokens. Its built-in opaque bearer endpoints do not satisfy the JWT requirement; first-party JWT issuance is a separate infrastructure adapter.

No login account or password is seeded in SocialWorldDb. Phase 3 configures Identity schema V1, GUID user/role IDs and Stores.MaxLengthForKeys=128, plus bearer validation and role policies. Migration `20261030060025_AuthSessionsAndRefreshTokens` adds `AuthSessions` and `RefreshTokens` with hash-only refresh storage, active-session lookup indexes, rowversion concurrency and SQL integrity constraints. Current checks, indexes, and runtime options are covered by the SQL/API tests in the [execution report](26-TEST-EXECUTION-REPORT.md). Registration now creates an empty `UserProfiles` row after the User role is assigned. If that insert fails, the profile row is deleted when present and then the user is deleted. Refresh still requires a confirmed email. Development login does not. Other authentication behavior is unchanged. Profile reads and avatar storage are Phase 6 and are recorded in [the profile sign-off](modules/PROFILES-PHASE-6-SIGNOFF.md).

## Browser session lifecycle

Phase 5.7 implements the five-minute signed access JWT in browser memory only. Never store it in localStorage/sessionStorage or URLs except SignalR's supported, restricted handshake mechanism. JWT validates signature, issuer, audience, expiry and claims sub/sid/jti. When `sid` is present, each authenticated request checks the live AuthSessions record, revocation, absolute expiry, suspension, and that the token role is still assigned. Issued tokens include `sid`. Index the session lookup; optimize only after measurements without weakening revocation.

The implementation generates 32 random refresh bytes, returns them only in a __Host-sw_refresh cookie with HttpOnly, Secure, SameSite=Strict, Path=/ and no Domain, and persists only SHA-256 hashes in RefreshTokens with family/session association and expiry. The rolling lifetime is seven days capped at a 30-day absolute session expiry.

Refresh consumes a token and creates its successor atomically. A reused consumed token revokes the entire session/family. Coordinate refresh single-flight per tab and across tabs (Web Locks/BroadcastChannel without broadcasting tokens) to avoid normal concurrent refresh becoming a false replay. Retry a failed request at most once after refresh.

Cookie-authenticated operations validate Origin and a server-issued CSRF token header. Phase 5.7 provides the safe CSRF bootstrap and protects login/refresh cookie flows against login CSRF and cookie abuse. Phase 5.8 applies the same contract to logout before revoking the server session and refresh family. Prefer one HTTPS origin with a Vite development proxy; if cross-origin is required use exact origins with credentials, never wildcard CORS. SameSite does not replace CSRF checks.

```mermaid
sequenceDiagram
  participant U as Browser / React
  participant A as API + Identity
  participant D as SQL Server
  U->>A: CSRF bootstrap then credentials
  A->>A: Validate credentials + lockout
  A->>D: Create session + refresh hash
  A-->>U: JWT in body + Secure HttpOnly refresh cookie
  U->>A: Bearer JWT on protected request
  A->>D: Check live session/account + resource access
  A-->>U: Authorized DTO
  U->>A: Refresh cookie + CSRF header
  A->>D: Atomically consume/replace refresh token
  A-->>U: New JWT + replaced cookie
  U->>A: Logout + CSRF protection
  A->>D: Revoke session and refresh family
  A-->>U: Clear cookie; browser clears memory/cache/hub
```

## Identity flows

Registration validates username/email/displayName/password confirmation and SQL-enforced normalized uniqueness. Phase 5.3 implements the validation and account-creation endpoint, Phase 5.4 connects its browser form and Phase 5.10 sends a purpose-bound confirmation token through the local mail sink. The account remains unconfirmed until `POST /api/auth/verify-email` succeeds and receives the default User role. Confirmed email is required outside Development; Development keeps the local verification flow available without blocking local sign-in. Password policy, lockout and rate limits are configured through Identity; no custom password hash. Do not seed a known admin password.

Login accepts email/password, requires an active account, and delegates password failure counting and lockout to Identity. Confirmed email is required outside Development. It returns a generic 401 for invalid account states so the response does not reveal which check failed. Success returns the five-minute access JWT and sets the refresh cookie. Passwords require 12 characters, including a lowercase letter, an uppercase letter, a digit, and a non-alphanumeric character.

Forgot-password returns a generic response regardless of existence. Phase 5.9 uses a purpose-bound expiring Identity reset token and a local mail sink outside served/committed folders; the default sink is `%TEMP%\\SocialWorld\\mail`. Phase 5.10 uses the same sink for one-hour email-confirmation tokens and generic resend acknowledgements. The React routes `/forgot-password`, `/reset-password`, `/verify-email`, and `/account/password` call those APIs. Reset and verification links default to `https://localhost:5173`. Reset and verification URLs are never logged. Production verification must be enabled before posting. Successful password change or reset revokes affected sessions; suspension immediately blocks API and hub activity. The browser restores a session by calling refresh once, including across tabs through the Web Locks API, and does not store the access token in web storage.

## Resource authorization

Ownership comes from the authenticated sub claim. Phase 7 implements the relationship part of this rule for follow lists: a private account's follower and following lists are 404 to anyone except the owner and approved followers, a follow request can be approved or declined only by its recipient, and suspended accounts are excluded from lists and counts. Phase 8 adds bidirectional blocks: a block hides the other account's profile and avatar, removes both-direction follows and requests, and refuses new follows across the pair. ContentAccessPolicy grants an active owner or permitted public/accepted-follower viewer and denies blocks in either direction, removed/moderated/archived/expired content and suspended accounts. Apply it to lists, detail, media, search and event recipients. Saved lists belong only to their owner. Conversation access additionally requires retained active membership.

Moderator and Admin policies are purpose-specific and audited. They do not silently override privacy for ordinary social queries. Direct client-supplied role, user or group IDs never grant authority.

Phase 5 tests must include token tampering, expiration, CSRF, rotation races/replay, revocation, generic recovery responses, lockout, uniqueness, unauthorized ownership and browser reload/refresh bootstrap. See [security](15-SECURITY-DESIGN.md).
