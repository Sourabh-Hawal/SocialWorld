# Authentication identity module

Status: Phase 5.2 complete, 3 November 2026 (Asia/Calcutta). This module fixes the runtime Identity, password, lockout and role policy against the installed schema and stops before registration or login APIs.

## Implemented behavior

- Runtime Identity uses schema V1 and `Stores.MaxLengthForKeys = 128`, matching the installed migrations and login/token key columns.
- Email addresses are unique. Usernames accept only ASCII letters, numbers and underscores; the database remains authoritative for the 3-30 character boundary.
- Passwords require at least 12 characters. New users are lockout-enabled, with five failed attempts producing a 15-minute lockout window.
- Sign-in requires confirmed email. Identity's default token providers remain registered for the later verification and password recovery workflows.
- GUID-backed `User`, `Moderator` and `Admin` role services are registered, and the deterministic seeded roles remain unchanged. No account or password is seeded.
- The frontend contains presentation-only `/login` and `/register` screens with client-side validation. They do not claim API registration/login until WBS 5.3-5.6 are complete.

## Important paths

- `src/SocialWorld.Infrastructure/DependencyInjection.cs`
- `src/SocialWorld.Infrastructure/Identity/ApplicationUser.cs`
- `src/SocialWorld.Infrastructure/Persistence/Configurations/IdentityRoleConfiguration.cs`
- `tests/SocialWorld.IntegrationTests/ApiFoundationTests.cs`
- `../SocialWorld_Frontend/src/pages/AuthPage.tsx`

## Verification

| Check | Result |
|---|---|
| `dotnet test tests/SocialWorld.IntegrationTests/SocialWorld.IntegrationTests.csproj --no-build --filter "FullyQualifiedName~Runtime_identity_stores_match_the_existing_migration_without_schema_writes"` | Pass: 1 passed, 0 failed, 0 skipped against the configured LocalDB instance |
| Runtime schema drift check | Pass: Identity V1, key length 128, required email uniqueness, password minimum 12 and existing migration have no pending changes |
| Database safety | Pass: the check performed no migration, reset, seed or account write |

## Boundary

Registration validation/API is the next approved task (WBS 5.3). Login, JWT issuance, refresh rotation, CSRF, logout, recovery, verification and connected browser session behavior remain later tasks.
