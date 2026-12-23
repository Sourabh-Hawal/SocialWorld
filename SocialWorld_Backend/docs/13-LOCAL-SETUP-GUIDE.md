# Windows local setup guide

Updated 2 November 2026, Asia/Calcutta, for the foundation runbook. Phase 6 later installed `UserProfiles` and `MediaAssets`. SocialWorldDb is installed on the selected LocalDB instance. See the [current handoff](CONTINUATION-HANDOFF.md) and [project status](25-PROJECT-STATUS.md) before continuing.

## Prerequisites and observed environment

| Component | Current evidence / next action |
|---|---|
| .NET | SDK 10.0.400 selected by backend global.json; every current project targets net10.0 / C# 14 |
| Database | User-selected `(localdb)\MSSQLLocalDB`; verified engine version 17.0.4025.3; Windows authentication; SocialWorldDb installed |
| Database client | Existing Microsoft MSSQL VS Code extension; use it to inspect the selected instance |
| Command-line SQL | sqlcmd was found during prerequisite inspection; current SQL commands and outcomes are recorded in the execution report |
| EF / Identity | Packages and local dotnet-ef pinned to 10.0.13; packages.lock.json files retain the resolved graphs |
| Node / npm | Last planning inspection found Node 16.20.2 / npm 8.19.4; recheck and use a supported project environment before Phase 4 |
| Git | Previously unavailable on PATH; verify the existing installation before future Git work |

Do not install another SQL Server instance merely to duplicate the selected LocalDB environment. SSMS is an optional additional client. LocalDB is a local development engine; production deployment requires a separately reviewed server, license, security and hosting plan.

Verify tools in PowerShell:

```powershell
dotnet --info
dotnet --list-sdks
sqllocaldb info MSSQLLocalDB
node --version
npm --version
git --version
```

Official installation/reference sources are [.NET 10](https://dotnet.microsoft.com/download/dotnet/10.0), [LocalDB](https://learn.microsoft.com/en-us/sql/database-engine/configure-windows/sql-server-express-localdb), [MSSQL extension](https://learn.microsoft.com/en-us/sql/tools/visual-studio-code-extensions/mssql/mssql-extension-visual-studio-code), [SSMS](https://learn.microsoft.com/en-us/ssms/install/install), [Git](https://git-scm.com/download/win) and [Node.js](https://nodejs.org/en/download). Use free development editions under their applicable licenses; SQL Server Developer is for development/test rather than production.

## Restore and build

From the workspace, enter SocialWorld_Backend. Existing project files must not be overwritten by template commands.

```powershell
Set-Location .\SocialWorld_Backend
dotnet tool restore
dotnet restore SocialWorld.sln --locked-mode
dotnet build SocialWorld.sln --no-restore
```

The local tool is dotnet-ef 10.0.13. NuGet.Config declares the package source and lockfiles make dependency resolution reproducible. Locked restore and build passed with zero warnings/errors in the final Phase 2 run; consult the [execution report](26-TEST-EXECUTION-REPORT.md) for exact commands/results. Preserve the existing migration instead of generating InitialAccounts again.

## Connect with the existing MSSQL extension

Create/select a connection to server `(localdb)\MSSQLLocalDB` with Windows integrated authentication and select the installed SocialWorldDb. For a fresh environment, select master before database creation. Local-only connection settings may trust the development certificate; production TLS needs a reviewed certificate policy.

Run this read-only query in the selected connection:

```sql
SELECT SERVERPROPERTY('ProductVersion') AS ProductVersion,
       SERVERPROPERTY('Edition') AS Edition,
       DB_NAME() AS ConnectedDatabase;
```

Verify the selected instance in the connection UI as well. The extension supplies a client; the SQL engine stores data. A connection-string change neither installs schema nor copies existing records.

The design-time default is:

```text
Server=(localdb)\MSSQLLocalDB;Database=SocialWorldDb;Integrated Security=true;Encrypt=true;TrustServerCertificate=true
```

SOCIALWORLD_CONNECTION_STRING optionally overrides that default for the current process. The factory accepts only the selected LocalDB instance and SocialWorldDb with Windows authentication, no explicit username/password, no attached database file and no User Instance. Test fixtures separately opt into their own validated test names. Remote servers, arbitrary databases and credentials are rejected by current write tooling.

## Install the schema through one alternative

Inspect [database scripts](07-DATABASE-SCRIPTS-GUIDE.md) and migration SQL before applying changes. Existing data is preserved; do not reset a pre-existing database.

Path A uses authoritative EF migrations:

```powershell
dotnet ef database update --project src/SocialWorld.Infrastructure --startup-project src/SocialWorld.Infrastructure
```

Path B uses the generated SQL installer. Run the existence-checked creation script against master, then schema SQL against the selected database:

```powershell
sqlcmd -S '(localdb)\MSSQLLocalDB' -E -d master -b -i database/01-create-database.sql
sqlcmd -S '(localdb)\MSSQLLocalDB' -E -d SocialWorldDb -b -i database/02-full-schema.sql
```

Alternatively execute those files in the MSSQL extension with the same explicit connection/database selection. 02-full-schema.sql records the EF migration history and does not switch the database with USE. Do not create tables manually and then run the initial migration as a second schema creator. EF update after Path B should recognize the recorded migration.

The initial migration seeds User, Moderator and Admin. 03-seed-roles.sql is a consistent rerunnable role seed, not an additional required installation path. It never creates an administrator account or password. 04-seed-development-data.sql explicitly defers user seeding to a Development-only Identity service in Phase 5; do not insert dummy hashes or plaintext passwords.

Verify the seven Identity tables, `AuthSessions`, `RefreshTokens`, three roles, named indexes/checks, FK actions and dbo.__EFMigrationsHistory using 05-useful-queries.sql and the schema reference queries. Profile and social tables are not present yet. The guarded reset script is destructive, local-only, manual and requires separate explicit confirmation; it is not part of installation or testing.

## Tests and migrations

```powershell
dotnet test tests/SocialWorld.UnitTests/SocialWorld.UnitTests.csproj --no-restore
dotnet test tests/SocialWorld.IntegrationTests/SocialWorld.IntegrationTests.csproj --no-restore
dotnet ef migrations list --project src/SocialWorld.Infrastructure --startup-project src/SocialWorld.Infrastructure
dotnet ef migrations has-pending-model-changes --project src/SocialWorld.Infrastructure --startup-project src/SocialWorld.Infrastructure
```

Integration tests need permission to create uniquely named SocialWorld_Tests_<32 lowercase hex> databases on this LocalDB instance. They never use SocialWorldDb for test data or reset it. Cleanup removes only databases created/owned by the current fixture.

For a later schema change, update mappings and generate a reviewed migration:

```powershell
dotnet ef migrations add MeaningfulChange --project src/SocialWorld.Infrastructure --startup-project src/SocialWorld.Infrastructure --output-dir Persistence/Migrations
dotnet ef migrations script --idempotent --project src/SocialWorld.Infrastructure --startup-project src/SocialWorld.Infrastructure --output database/02-full-schema.sql
```

Review before applying. Refresh generated migration SQL/dictionary/ERD, review the read-only catalog queries and retain a deployment/rollback plan. After Phase 3 adds the API composition root, review whether command startup-project paths should change.

## Later application setup

Phase 3 introduces API configuration, HTTPS development certificates, CORS, middleware and real launch URLs. Phase 4 introduces Vite/TypeScript with React and React DOM exactly 19.3.0. The earlier Node 16 installation is unsuitable for the proposed modern frontend toolchain; select a compatible supported project Node environment without disrupting neighboring apps.

Phase 3 API startup uses `scripts/Initialize-Development.ps1` to preserve or create a user-secrets JWT signing key and check/create the HTTPS development certificate. It never prints the key or changes the database. Run the API with `dotnet run --project src/SocialWorld.Api --launch-profile https`; the development Swagger UI is `https://localhost:7443/swagger`. Production does not map OpenAPI/Swagger. Login, registration, token issuance, session workflows and CSRF remain later Phase 5 tasks after the installed 5.1 schema.

React dependency installation, lockfile creation, npm ci and npm run dev belong to that phase. Recheck exact published packages and peer requirements then. Existing approved static branding is retained.

No paid mail/storage/authentication service is needed for local development. Future public hosting, domain, certificates, backups, storage and operational costs are separate decisions. For a full SQL Server move, review configuration and permissions, deploy the same migrations, then plan backup/restore or data transfer separately if existing data must move.

