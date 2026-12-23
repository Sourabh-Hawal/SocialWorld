# Backend architecture

Updated 2 November 2026, Asia/Calcutta. Phase 2 persistence, Phase 3 HTTP foundation, Phase 4 frontend foundation and Phase 5.1 session/refresh persistence are complete. The solution has no pending model changes; detailed outcomes are in the [execution report](26-TEST-EXECUTION-REPORT.md). Identity/password configuration and account workflows remain later Phase 5 tasks.

## Current projects and dependencies

| Project | References | Current responsibility |
|---|---|---|
| SocialWorld.Domain | None | Framework-independent User, Moderator and Admin role names in Accounts/SystemRoles.cs |
| SocialWorld.Infrastructure | Domain, Application | EF Core SQL Server/Identity account persistence, mappings, guarded design-time configuration, readiness probe and authoritative migrations |
| SocialWorld.Application | Domain | Focused readiness contract for infrastructure; future use cases/DTOs are added by their owning modules |
| SocialWorld.Api | Application, Infrastructure | Configuration, HTTP pipeline, safe errors, JWT validation, policies, rate limits, OpenAPI, health and logging |
| SocialWorld.UnitTests | Infrastructure | Connection-target safety tests |
| SocialWorld.IntegrationTests | Infrastructure | Real LocalDB installation, model and SQL integrity tests |

All four projects target net10.0. Directory.Build.props selects C# 14, nullable reference checking, deterministic builds, warnings as errors and package lockfiles. global.json pins installed SDK 10.0.400 with preview and roll-forward disabled. EF Core SQL Server, EF design tooling and Identity EF packages are pinned to 10.0.13; the local tool manifest pins dotnet-ef to the same patch.

## Identity account baseline

ApplicationUser extends IdentityUser<Guid> with DisplayName, CreatedAtUtc and IsSuspended. Its constructor enables lockout. SocialWorldDbContext extends IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>. Domain does not reference Identity or EF.

The baseline deliberately uses Identity schema V1: seven Identity tables, GUID account/role keys, integer claim keys and framework composite join/token/login keys. Passkeys are not enabled. Context model creation rejects an unexpected IdentityUserPasskey entity so an unreviewed later schema switch cannot silently add a table.

ApplicationUserConfiguration sets required bounded account fields, normalized username/email uniqueness, UTC creation handling, account defaults and named checks. PhoneNumber is bounded to 256 characters. IdentityRoleConfiguration owns deterministic role seeds and required normalized role uniqueness. Login/token key components have explicit length 128. Every baseline FK uses DeleteBehavior.NoAction; account removal must clean dependants deliberately.

The creation converter rejects explicitly supplied non-UTC timestamps and restores UTC kind when reading the datetime2 value. SQL defaults use SYSUTCDATETIME(); direct SQL writers must also supply UTC. Patched System.Security.Cryptography.Pkcs 10.0.13 is pinned to resolve the SqlClient transitive advisory without suppressing dependency auditing.

Identity ConcurrencyStamp remains the framework concurrency token. Phase 5.1 adds `AuthSessions` and `RefreshTokens` with rowversion concurrency, hash-only refresh storage, lookup indexes, replacement-chain constraints and NO ACTION foreign keys. User-facing registration, login, token issuance, refresh rotation and authorization workflows remain later Phase 5 tasks.

## SQL configuration and tooling boundary

SqlServerConfiguration.CreateOptions configures the SQL Server provider with compatibility level 160. The selected local engine is `(localdb)\MSSQLLocalDB`. The actual LocalDB database compatibility is 170; changing the provider generation setting does not alter that database setting.

DesignTimeSocialWorldDbContextFactory uses the optional SOCIALWORLD_CONNECTION_STRING environment variable, otherwise the reviewed Windows-authenticated SocialWorldDb LocalDB default. Its validator restricts design-time writes to the selected instance and database, rejects explicit user/password credentials, AttachDbFilename and User Instance, and permits isolated test names only through an explicit test-only opt-in.

Encrypt=true and TrustServerCertificate=true are confined to the local default. They are not a production TLS policy. A future full SQL Server target needs reviewed host configuration, real certificate/authentication settings, schema deployment and a separately planned data transfer where existing LocalDB data must move. A connection string change does not copy data.

## Phase 3 host and later authentication

The following application behaviors remain future work:

| Project | Planned references | Responsibility |
|---|---|---|
| Application use cases | Domain/Application | Registration, profile/social workflows, DTO validation and policy-aware operations |
| Authentication workflows | Application/Api/Infrastructure | Login, JWT issuance, sessions, refresh rotation, CSRF and password/email flows in Phase 5 |
| Infrastructure extensions | Application, Domain | Implement future application contracts when their modules exist |

Future runtime Identity registration must explicitly select IdentitySchemaVersions.Version1 and Stores.MaxLengthForKeys=128, matching the design-time model. Any later passkey/schema-version change requires a reviewed migration. JWT/session/refresh-token workflows arrive in Phase 5.

The host will add HTTPS, exact-origin CORS where needed, Serilog, sanitized ProblemDetails, authentication/authorization, rate limits and separate liveness/readiness checks. Built-in OpenAPI generation with one compatible Swagger UI viewer is proposed. SignalR arrives with actual notification/message modules.

Controllers will bind DTOs, identify the caller and invoke application use cases. Persistence stays in Infrastructure; avoid generic repositories that duplicate EF. Use cancellation-aware async operations and bounded DTO projections.

## Verification and extension

Tests use xUnit. Integration fixtures create only uniquely named SocialWorld_Tests_<32 lowercase hex> databases on the selected LocalDB instance, verify the target before writes, and clean only databases owned by that fixture. They never reset SocialWorldDb. EF installation and generated-SQL installation are alternatives that must preserve the same migration history.

No WebApplicationFactory, API route, middleware or browser-auth test is claimed in Phase 2. Add those with the API host. For a schema change, update mappings, generate/review migration SQL, execute focused real-SQL tests and synchronize dictionary, ERD and generated scripts before marking it complete.

