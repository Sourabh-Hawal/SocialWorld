# Authentication password recovery and change

Phase 5.9 implementation report, 5 November 2026.

## Scope

This module adds forgot-password acknowledgement, purpose-bound password reset, authenticated password change and a development-only mail sink. React recovery forms and browser session-store work remain in WBS 5.13/5.14.

## Implemented behavior

- `POST /api/auth/forgot-password` accepts a validated email and returns the same `202` acknowledgement for existing, unknown and suspended accounts.
- Existing active accounts receive an ASP.NET Core Identity password-reset token with a one-hour lifespan. The reset URL is written as JSON mail outside the repository and served tree at `%TEMP%\\SocialWorld\\mail` by default. Message bodies and reset URLs are not logged.
- `POST /api/auth/reset-password` accepts the email or user ID, token and matching 12–128 character new password. Identity consumes the purpose-bound token once; success revokes every active session for that account and returns `204`.
- `POST /api/auth/change-password` requires the current bearer session, validates the current password and matching new password, revokes every active session after success and returns `204`.
- Invalid reset tokens, expired tokens, wrong current passwords and invalid password values use generic failure responses without account or token disclosure.

Implementation paths:

- `src/SocialWorld.Api/Accounts/AuthController.cs`
- `src/SocialWorld.Api/Accounts/PasswordModels.cs`
- `src/SocialWorld.Api/Accounts/AuthenticationTokenService.cs`
- `src/SocialWorld.Application/Common/Email/IEmailSender.cs`
- `src/SocialWorld.Infrastructure/Email/DevelopmentEmailSink.cs`
- `src/SocialWorld.Infrastructure/DependencyInjection.cs`

## Verification status

- Solution build: passed with 0 warnings and 0 errors.
- Unit tests: 62 passed, 0 failed, 0 skipped.
- The three SQL-backed focused tests for forgot-password/mail sink, reset-password/session revocation and change-password/multi-session revocation passed against isolated LocalDB databases on 11 November 2026. The reset test confirms pre-reset sessions are revoked while the post-reset session remains active.

Phase 5.9 is complete. The later Phase 5 sign-off on 12 November 2026 connected the React recovery screens and recorded the full LocalDB run.
