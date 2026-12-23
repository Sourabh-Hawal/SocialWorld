# Security design and threat model

Status, 5 November 2026: Phase 5.7 enforces the JWT/session/refresh/CSRF controls described below; later feature modules still add their resource-specific authorization and revocation paths.

Trust boundaries are browser → API, API → SQL, API → local media, and authenticated hub → other recipient. Browser input, resource GUIDs, filenames, role claims supplied by clients and uploaded bytes are untrusted. Identity and current server-side account/session/resource state determine authority.

| Threat | Required control | Verification |
|---|---|---|
| IDOR / private data leakage | Authenticated principal, ownership and shared ContentAccessPolicy on queries/downloads/events | Two-user cross-account/API/media/hub tests |
| Credential guessing / enumeration | Identity lockout, generic recovery errors, scoped rate limits and no password logging | Incorrect-login/lockout/recovery tests |
| JWT theft/replay | Memory-only short JWT, secure refresh cookie, hash-only storage, atomic rotation, family revocation | Expiry/tampering/reuse/rotation-race tests |
| CSRF / login CSRF | Secure SameSite cookie, Origin validation, server CSRF token header on cookie flows | Missing/foreign token/origin tests |
| XSS | React escaped text, no raw caption HTML, no untrusted SVG upload, CSP, safe URL scheme checks | Script/caption/link payload tests |
| SQL injection | Parameterized EF queries; parameterized raw SQL only when reviewed | Special input tests, source review |
| Malicious files / traversal | Bounds, signature/decode checks, generated names, canonical root containment, protected reads | Oversize/corrupt/polyglot/traversal tests |
| Hub impersonation / group leak | Server-selected identity/groups, per-invocation/member/recipient checks; restricted query token paths | Nonmember/block/reconnect tests |
| Sensitive logging/config | Redacted Serilog, no bodies/auth headers/cookies/reset links; secrets outside Git | Capture log and source scans |
| Privilege abuse | Role + purpose-specific policy, session revocation, immutable moderation/audit events | Moderator/admin permission matrix |
| Request/resource exhaustion | Bounded payload/page/upload limits, cancellation, rate limits, pixel limits | Boundary/load/cancellation tests |

Do not log access_token query parameters from SignalR handshakes. Already-authorized persistent hub connections must be disconnected or rechecked when their session/account is revoked; transport connection lifetime alone is not authorization.

Private content respects blocks in either direction, current privacy, accepted following, content deletion/archive/moderation and story expiration. Moderators access report material through an explicit audited policy, never a blanket bypass for normal feeds.

HTTPS is required for Secure cookies, including local browser testing. Secrets use .NET user secrets/environment; VITE_* variables are public browser configuration and must never contain secrets. JWT keys must be generated independently per environment and rotated with an appropriate overlap policy.

The standards/issuer approach for first-party JWT issuance must be reviewed before production; do not describe Identity's proprietary tokens as JWT/OIDC. Phase 5.7 uses the configured HS256 issuer/audience contract for local development. Security work accompanies every module. Phase 20 reviews and strengthens implemented controls rather than introducing security for the first time.

See [auth](09-AUTHENTICATION-AUTHORIZATION.md), [media](10-FILE-STORAGE-DESIGN.md), [testing](16-TESTING-STRATEGY.md), and the risk register in [status](25-PROJECT-STATUS.md).
