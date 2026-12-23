# Database scripts and migrations guide

Schema definition, 2 December 2026: thirteen EF Core migrations are authoritative, ending with `20261201114143_ReportingModeration`. Phase 18 adds Reports, ModerationActions and AuditLogs with typed target checks, moderator-action checks and audit indexes. The generated idempotent database/02-full-schema.sql and versioned review SQL accompany the migration. The schema has 36 application tables plus history and 61 NO ACTION foreign keys. Review installation and verification results in the [execution report](26-TEST-EXECUTION-REPORT.md); SocialWorldDb remains on the selected LocalDB instance. See also the [database README](../database/README.md).

## Alternative installation paths

Path A: use pinned dotnet-ef 10.0.13 and the existing EF migration against the selected local instance. Path B: apply generated full installation SQL, including __EFMigrationsHistory updates. Both record the same migration identity, so subsequent EF updates skip an already applied migration. These are alternative installers; neither requires independently recreating the tables. Earlier phase gates verified clean installs and cross-path reruns in the real LocalDB integration suite; the execution report records the Phase 12 migration outcomes separately.

Path A, from SocialWorld_Backend. Review the existing migration/SQL before updating; do not generate InitialAccounts again:

```powershell
dotnet tool restore
dotnet restore SocialWorld.sln --locked-mode
dotnet build SocialWorld.sln --no-restore
dotnet ef database update --project src/SocialWorld.Infrastructure --startup-project src/SocialWorld.Infrastructure
```

The design-time context factory enables Infrastructure as the startup project. It defaults to the selected Windows-authenticated LocalDB source and SocialWorldDb; optional SOCIALWORLD_CONNECTION_STRING must pass the same strict local guard. No SQL login credentials, AttachDbFilename or arbitrary database target are accepted by this tooling. After the API exists, review its runtime wiring before changing startup-project commands.

Path B, from SocialWorld_Backend with sqlcmd installed:

```powershell
sqlcmd -S '(localdb)\MSSQLLocalDB' -E -C -d master -b -i database/01-create-database.sql
sqlcmd -S '(localdb)\MSSQLLocalDB' -E -C -d SocialWorldDb -b -i database/02-full-schema.sql
```

Check each command succeeds before continuing. The existing MSSQL VS Code extension can execute the same scripts with Windows authentication and the corresponding database selected. Script 02 has no USE statement; select the intended application catalog, never master. Trusting the certificate here is a local-development setting; production TLS needs separate configuration. Script 03 is optional because InitialAccounts already inserts the three roles. Script 04 deliberately inserts no users.

## Implemented script contract

| Script | Purpose and order | Rerun / data changes | Rollback and verification |
|---|---|---|---|
| 01-create-database.sql | Selected LocalDB master connection; create SocialWorldDb only if absent | Verified safe rerun; no recreation | Requires LocalDB/master; removal requires explicit destructive approval |
| 02-full-schema.sql | Generated idempotent migration SQL after 01; alternative to EF update | Adds implemented schema/history; rerun skips applied migration IDs | Review and back up; inspect tables, constraints and __EFMigrationsHistory |
| 03-seed-roles.sql | Optional supplement after schema; same stable IDs and User/Moderator/Admin names as the migration | Inserts missing roles, preserves stamps/extra roles/memberships, rejects identity collisions; no accounts/passwords | Transactional, rerunnable; executed twice and checked in both install paths |
| 04-seed-development-data.sql | Explicit Phase 5 account-seed deferral | Prints an explanation and writes nothing | Future opt-in Development seed must use Identity/UserManager and externally supplied credentials |
| 05-useful-queries.sql | Read-only migration history, role names, installed table counts including `UserProfiles` and `MediaAssets`, and membership totals | No writes; verified against installed schema | No hashes/tokens/personal data output |
| 06-reset-local-database.sql | DESTRUCTIVE â€” LOCAL DEVELOPMENT ONLY; explicit instance/database checks and confirmation | Deletes local data; never automatic | Backup first; never QA/staging/production; rebuild only through one installation path |

The thirteen versioned review SQL artifacts are listed in the [database README](../database/README.md), ending with `database/migrations/20261201114143_ReportingModeration.sql`. `02-full-schema.sql` is generated idempotent installation SQL through that migration. Phase 16 adds Stories, StoryMedia and StoryViews; Phase 17 adds ReelViews; Phase 18 adds Reports, ModerationActions and AuditLogs. Review the expiry/deletion checks, protected media FKs, distinct-view keys, typed report target checks, moderation action check and audit indexes in both migration and generated SQL before applying it. The five files under reference/{tables,primary-keys,foreign-keys,indexes,constraints} are read-only catalog queries for installed definitions, not competing DDL installers. 

## Migration change workflow

Change entities/mappings â†’ generate migration â†’ inspect Up/Down and generated SQL â†’ run SQL Server integration tests â†’ refresh full schema, dictionary and ERD â†’ document the deployment/rollback plan â†’ apply only to authorized local database. Test fixtures use a separate unique database name and cannot reset SocialWorldDb.

Rollback is not assumed safe for data-bearing migrations. Prefer forward corrective migrations; review backup/restore or downgrade SQL before a rollback. A 12 November 2026 catalog read of `SocialWorldDb`, with no personal rows printed, shows 12 tables (seven Identity tables, `AuthSessions`, `RefreshTokens`, `MediaAssets`, `UserProfiles`, and history), 12 foreign keys, 24 checks, 12 named defaults, and 18 non-primary indexes. The same read shows three roles, 12 accounts, 9 profile rows, and 0 media assets. The database was not reset. Three accounts that predate the profile migration still have no profile row until that owner reads the profile. Actual local database compatibility is 170; SQL provider generation compatibility is 160. The destructive reset script was inspected but never executed, and is never part of setup or tests.

