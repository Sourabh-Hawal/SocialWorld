# Database foundation

Phase: 2. WBS: 2.1-2.9 Complete. Updated 26 October 2026, Asia/Calcutta.

Status: complete. SocialWorldDb is installed with migration 20261016123309_InitialAccounts / EF 10.0.13. Locked restore/build pass with zero warnings/errors, 25 unit and 106 real LocalDB integration cases pass with zero failures/skips, and the model has no pending changes. Detailed commands and outcomes are recorded in the [execution report](../26-TEST-EXECUTION-REPORT.md).

## Purpose, requirements and scope

Provide the real SQL Server/EF Core account foundation required before the API host. The selected local engine is `(localdb)\MSSQLLocalDB`, verified version 17.0.4025.3, using SocialWorldDb and Windows authentication. The existing MSSQL editor extension connects to this installed engine. Actual database compatibility is 170; provider SQL generation uses compatibility 160.

Requirements are the master's SQL Server/Identity/EF migration, scripts, data dictionary, ERD, security and incremental testing requirements. The approved work includes minimal Domain/Infrastructure projects and two test projects. Application/API composition, React setup and authentication workflows belong to later phases.

## Implemented components

| Path | Responsibility |
|---|---|
| src/SocialWorld.Domain/Accounts/SystemRoles.cs | Framework-independent User/Moderator/Admin role names |
| src/SocialWorld.Infrastructure/Identity/ApplicationUser.cs | Identity GUID user with display name, UTC creation and suspension state |
| src/SocialWorld.Infrastructure/Persistence/SocialWorldDbContext.cs | Identity schema V1 seven-table model; rejects unexpected passkey entities |
| Persistence/Configurations/ApplicationUserConfiguration.cs | Length/nullability/default/index/check rules for accounts |
| Persistence/Configurations/IdentityRoleConfiguration.cs | Role mapping and deterministic HasData seeds |
| Persistence/SqlServerConfiguration.cs | SQL Server compatibility level 160 and guarded local connection validation |
| Persistence/DesignTimeSocialWorldDbContextFactory.cs | Secure default/environment selection for EF tools |
| Persistence/Migrations/ | Authoritative EF migration, generated designer metadata and model snapshot |
| tests/SocialWorld.UnitTests/ | Local connection guard tests |
| tests/SocialWorld.IntegrationTests/ | Real LocalDB alternative-installation and relational integrity tests |

Persistence paths in shortened rows are relative to src/SocialWorld.Infrastructure/. Every project targets net10.0; C# 14 / SDK 10.0.400 and EF/Identity/tool 10.0.13 are pinned. Package lockfiles retain resolved dependencies.

## Tables, business rules and security

The implemented baseline comprises AspNetUsers, AspNetRoles, AspNetUserRoles, AspNetUserClaims, AspNetRoleClaims, AspNetUserLogins and AspNetUserTokens. Identity is the only account store. User/role IDs are GUIDs, claims IDs are integer identities and framework associations retain composite keys.

Required username/normalized username fields are bounded to 30 characters; SQL checks enforce the planned 3-30 ASCII letters/digits/underscore format, with uppercase normalized usernames. Required email/normalized email fields are bounded to 256 and individually nonblank; normalized email uniqueness is a SQL constraint rather than application validation alone. SQL does not implement full email-address validation; Phase 5 adds Identity/application validation.

DisplayName is required, nonblank and bounded to 80. PhoneNumber is nullable nvarchar(256). Creation defaults to SYSUTCDATETIME() and maps to datetime2(7); reads restore DateTimeKind.Utc. Account defaults cover lockout, failed count, confirmation/security flags and suspension. Failed-access count cannot be negative.

UserNameIndex, EmailIndex and RoleNameIndex enforce normalized uniqueness. All six Identity FKs use NO ACTION, so dependent records prevent accidental account/role cascades. Identity ConcurrencyStamp remains the framework concurrency token. Detailed actual column/default/key definitions are in the [dictionary](../06-DATABASE-DATA-DICTIONARY.md) and [ERD](../23-DATABASE-ERD.md).

User, Moderator and Admin roles have deterministic IDs/stamps and uppercase normalized names. They are roles, not seeded accounts. No plaintext password, dummy password hash or known administrator account is inserted. Session/refresh, profile/media and social tables remain proposed for their owning phases.

## Installation and manual verification

Use [the setup guide](../13-LOCAL-SETUP-GUIDE.md) and [script guide](../07-DATABASE-SCRIPTS-GUIDE.md).

1. Verify the exact LocalDB instance/version and select the Windows-authenticated connection.
2. Restore the pinned tool/packages and build the solution.
3. Review the migration and generated SQL.
4. Choose EF database update or generated full-schema SQL; both represent the same migration history.
5. Inspect seven Identity tables, dbo.__EFMigrationsHistory, three normalized roles, required indexes/checks and FK actions.
6. Run unit/integration suites and check that no model changes remain unrepresented by a migration.

There are no UI screens or HTTP endpoints in this module. A React-to-API request cannot yet be demonstrated. Here the EF design-time factory creates the configured context, EF translates the reviewed migration, and SQL Server enforces the schema.

## Script and data lifecycle

database/01-create-database.sql creates only when absent. 02-full-schema.sql is generated installation SQL with migration history. 03-seed-roles.sql is a consistent rerunnable seed. 04-seed-development-data.sql explicitly defers account seed data to a safe Development-only Phase 5 Identity service. 05-useful-queries.sql operates only on existing baseline tables. Generated migration/reference artifacts describe the same authority.

06-reset-local-database.sql is destructive, guarded, local-only and manual. It requires explicit confirmation and is never invoked by setup or tests. Preserve existing SocialWorldDb data unless a separate approved task authorizes removal.

SOCIALWORLD_CONNECTION_STRING is optional. The factory restricts it to the selected Windows-authenticated LocalDB/application database and rejects explicit credentials, AttachDbFilename and User Instance. Tests separately opt into strict generated database names; they clean only databases owned by their fixture.

## Tests and evidence

The final run passed all 25 unit and 106 integration cases. Both EF and generated-SQL installation paths pass the same baseline/type/history, normalized-key insert/update/race, field-boundary, six-FK orphan/deletion, composite-key, default/UTC, rollback, real Identity concurrency and rerun/data-preservation checks. Machine-readable local TRX results and exact commands are linked from the centralized execution report.

Installed catalog checks confirm seven Identity tables plus history, three roles, zero users, six FKs, eight checks, seven named defaults and seven non-primary indexes. Script 01 was safely rerun; script 03 was executed twice; script 04 remains a no-op; script 05 and all five reference queries execute successfully. A reserved diagnostic alias was fixed to `[RowCount]`. The reset script was never run, and zero isolated databases remain after fixture cleanup.

Creation timestamps default to SYSUTCDATETIME(); EF rejects explicit non-UTC values and restores UTC kind on reads. Development user/password workflows remain Phase 5. Current WBS progress is 27 of 168 tasks complete. Stop here; Phase 3 Backend Foundation starts only on the next continuation instruction.

Integration tests use real SQL Server LocalDB rather than EF InMemory/SQLite. Their database pattern is SocialWorld_Tests_<32 lowercase hex>. They never seed/migrate/reset SocialWorldDb. API/frontend/E2E tests are not applicable until their respective projects exist.

## Limitations and extension

The persistence model alone does not register users, hash new passwords, log in, issue JWTs, send email, enforce caller authorization or serve content. Introduce those in their approved phases and update SQL/dictionary/ERD/tests together.

When runtime Identity DI is added, explicitly retain IdentitySchemaVersions.Version1 and Stores.MaxLengthForKeys=128. A later passkey/schema version or key-length change needs a reviewed migration.

For a full SQL Server host, review configuration/authentication/TLS/permissions and apply the authoritative schema. Moving existing LocalDB records requires a separate backup/restore or transfer plan; changing connection configuration does not move data. Add application interfaces, host middleware, deployment policies and new business tables only as the roadmap authorizes them.

