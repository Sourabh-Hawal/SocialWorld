# Authentication schema module

Status: Phase 5.1 complete, 2 November 2026 (Asia/Calcutta). The session and refresh-token persistence foundation is installed in the existing `SocialWorldDb` LocalDB database. The next approved task is WBS 5.2, Identity/password/roles configuration.

## Implemented

- Added `AuthSession` and `RefreshToken` entities under Infrastructure persistence.
- Added EF Core configurations and migration `20261030060025_AuthSessionsAndRefreshTokens`.
- Added `AuthSessions` with GUID identity, user ownership, UTC creation and absolute expiry, optional revocation, rowversion concurrency, active-user/expiry lookup indexes and timestamp checks.
- Added `RefreshTokens` with GUID identity, session ownership, fixed `binary(32)` token hash storage, family grouping, UTC lifecycle timestamps, optional replacement link, rowversion concurrency, unique token hash, session/family indexes and a filtered unique replacement index.
- Applied `DeleteBehavior.NoAction` to the user, session and self-replacement foreign keys. SQL checks reject invalid expiry/order values and self replacement.
- Updated the generated full schema and versioned migration SQL under `database/`.
- Updated the actual dictionary and ERD to identify the installed session tables; profile and social tables remain future work.

## Important paths

- `src/SocialWorld.Infrastructure/Persistence/Authentication/AuthSession.cs`
- `src/SocialWorld.Infrastructure/Persistence/Authentication/RefreshToken.cs`
- `src/SocialWorld.Infrastructure/Persistence/Configurations/AuthSessionConfiguration.cs`
- `src/SocialWorld.Infrastructure/Persistence/Configurations/RefreshTokenConfiguration.cs`
- `src/SocialWorld.Infrastructure/Persistence/Migrations/20261030060025_AuthSessionsAndRefreshTokens.cs`
- `database/migrations/20261030060025_AuthSessionsAndRefreshTokens.sql`
- `tests/SocialWorld.IntegrationTests/AuthSessionSchemaTests.cs`

## Verification

- Existing `SocialWorldDb` was migrated additively; no reset or account deletion was used.
- Migration history contains `20261016123309_InitialAccounts` and `20261030060025_AuthSessionsAndRefreshTokens`.
- Database retains the three seeded roles and zero user accounts.
- The integration suite passed 153 tests with zero failures or skips, including EF and generated-SQL installation paths, metadata, constraints, foreign keys, unique hash/replacement rules, delete behavior and transaction rollback.
- The unit suite passed 25 tests with zero failures or skips.
- EF reports no pending model changes. Generated full and versioned SQL contain no `USE` statements.

## Boundary

This task establishes storage only. Registration, password and role runtime behavior, login, JWT issuance, refresh rotation, CSRF, logout, email flows, browser session state and authentication UI remain WBS 5.2 onward.
