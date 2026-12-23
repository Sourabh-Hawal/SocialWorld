# Authentication unit and security tests

Phase 5.11 completion report, 6 November 2026.

## Scope

This module adds no-LocalDB unit and security coverage for authentication request validation, token/cookie policy, CORS/origin policy, JWT key requirements, Identity lockout defaults and the development mail sink. SQL/API/race integration remains WBS 5.12.

## Coverage added

- Registration, login, password-reset, change-password and email-verification DTO validation boundaries.
- CSRF token shape and uniqueness.
- Secure refresh-cookie and script-readable CSRF-cookie attributes.
- JWT signing-key strength and malformed-key rejection.
- Exact-origin CORS acceptance/rejection.
- Confirmed-email and five-attempt/15-minute Identity lockout defaults.
- Development mail-sink file output, process-local capture and cancellation behavior.

Implementation paths:

- `tests/SocialWorld.UnitTests/AuthenticationRequestValidationTests.cs`
- `tests/SocialWorld.UnitTests/AuthenticationSecurityPolicyTests.cs`
- `tests/SocialWorld.UnitTests/DevelopmentEmailSinkTests.cs`
- `tests/SocialWorld.UnitTests/SocialWorld.UnitTests.csproj`

## Verification

- Solution build: 0 warnings, 0 errors.
- Unit/security suite: 62 passed, 0 failed, 0 skipped.
- No SQL Server dependency was used by this module.

Residual deployment/security work remains bounded to later review: the development mail sink must be replaced or explicitly disabled before production, and SQL/API session/role-freshness/race assertions remain Phase 5.12/20 work. Do not start Phase 5.12 sign-off until the Phase 5.9 and 5.10 LocalDB gates are rerun.
