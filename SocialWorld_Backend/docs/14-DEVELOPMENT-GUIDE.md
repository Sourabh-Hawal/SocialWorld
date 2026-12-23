# Development guide

Updated 27 October 2026, Asia/Calcutta. Phase 2 persistence and Phase 3 backend foundation are complete: 25 unit/149 integration cases pass, the six-project solution builds cleanly and SocialWorldDb contains the initial migration. Completion evidence is maintained in the [test report](26-TEST-EXECUTION-REPORT.md) and [status](25-PROJECT-STATUS.md).

On NEXT MODULE or CONTINUE SOCIALWORLD, read status, [handoff](CONTINUATION-HANDOFF.md), [WBS](21-WBS.md), the saved [brief](MASTER-DEVELOPMENT-BRIEF.md), relevant decisions and module requirements. Inspect current code before changing it. WBS 2.1-2.9, 3.1-3.8, 4.1-4.8 and 5.1 are complete; the next bounded module is Phase 5.2 Identity/password/roles configuration. Extend the existing solution and retain the reviewed schema/data.

Explain objective, included/excluded scope, dependencies, schema/migrations/SQL, backend/API/UI, security, validation, tests, documents, acceptance and risks. Implement only approved work, update evidence and stop after its completion report.

## Current reproducible .NET workflow

Run from SocialWorld_Backend:

```powershell
dotnet tool restore
dotnet restore SocialWorld.sln --locked-mode
dotnet build SocialWorld.sln --no-restore
dotnet test SocialWorld.sln --no-restore
```

SDK 10.0.400, net10.0, C# 14 and aligned EF/Identity/tool patch 10.0.13 are current pins. Directory.Build.props enables nullable checking, deterministic output, warnings as errors and lockfiles. When intentionally updating dependencies, review package/license compatibility and lockfile changes; retain locked-mode verification. Do not upgrade a neighboring project or introduce paid dependencies.

Current source projects are Domain and Infrastructure. Do not generate unused Application/API placeholders. Domain holds framework-independent role names; Infrastructure owns Identity EF types, mapping, SQL configuration and migrations. Tests reference Infrastructure deliberately to exercise the real persistence model.

## Authoritative schema change workflow

1. Read the implemented dictionary/ERD and the future model's owning phase.
2. Change only the approved entities and Fluent API mappings.
3. Generate a named EF migration using the actual Infrastructure project/startup paths.
4. Review Up/Down, designer/snapshot and generated SQL, including data-loss and delete effects.
5. Regenerate database/02-full-schema.sql from migrations; synchronize role seeds and generated references without a competing handwritten schema.
6. Test both clean EF and clean generated-SQL installation on isolated LocalDB databases. Check reruns, migration history, model drift and relevant negative integrity cases.
7. Update dictionary, ERD, design/scripts/setup guides and module documentation.
8. Apply the reviewed migration only to the authorized local database, then record actual verification evidence.

[Setup](13-LOCAL-SETUP-GUIDE.md) and the [script guide](07-DATABASE-SCRIPTS-GUIDE.md) contain exact commands. EF migration installation and generated SQL installation are alternatives. The generated SQL must record migration history, and installation/role scripts must retain their selected connection rather than redirect test execution with USE SocialWorldDb.

Initial roles use deterministic identities and normalized names. Development user seeding is deferred to Phase 5 Identity tooling; no fabricated password hash or plaintext insert is allowed. Future content modules add their own tables rather than implementing the complete conceptual database ahead of approved work.

## SQL safety and isolation

The design-time factory accepts optional SOCIALWORLD_CONNECTION_STRING only for `(localdb)\MSSQLLocalDB` / SocialWorldDb with integrated Windows authentication, no explicit credentials, AttachDbFilename, User Instance or raw newline characters. Future SQL Server targets require reviewed host configuration, schema deployment and a separate existing-data transfer plan.

Integration fixtures use only their generated SocialWorld_Tests_<32 lowercase hex> databases, validate the target before writes and clean only databases they created. They must never migrate, seed or delete SocialWorldDb. Missing LocalDB access is an execution failure/blocker, not a reason to silently skip real SQL tests.

06-reset-local-database.sql is manual, destructive and local-only. Explicit user confirmation is required before execution; it is not called by setup, builds or tests. Review backups and rollback/data-restoration needs before any destructive migration or downgrade.

## Runtime Identity contract for later phases

Keep Identity schema V1 and Stores.MaxLengthForKeys=128 explicitly aligned when Phase 3/5 introduces runtime DI. The current context rejects unreviewed passkey entities. A schema-version/key-length change requires a new reviewed migration and matching runtime/design-time configuration.

Phase 2 persistence does not implement browser authentication. Later modules must use standard Identity password hashing, memory access tokens, secure refresh-cookie lifecycle, CSRF defenses and backend ownership checks as documented in the authentication/security designs.

## Definition of done and evidence

Mappings, migration/snapshot, generated SQL, dictionary, ERD and actual catalog agree. Applicable builds/tests pass; manual checks have repeatable steps. Record each command, result, failure and unexecuted check with the reason and remaining work. Do not equate a persistence build with an API or frontend build, and do not count EF InMemory as evidence of SQL Server integrity.

For feature modules, done also means real APIs, authorization, responsive frontend integration and applicable browser tests. Module documentation, WBS/status, decisions, test report and changelog must match implemented behavior.

## Code, documentation and source control

Use clear names, small classes/use cases, DI where needed and cancellation-aware async calls. Future controllers stay thin; React API access remains outside presentational components. Avoid unused repositories/services and unnecessary state libraries.

Each implemented module has docs/modules/<MODULE>.md covering purpose, requirements/business rules/workflow/screens, actual classes/APIs/tables, validation/authorization/errors, tests/evidence, limitations and extension steps. DATABASE-FOUNDATION.md documents this phase; future feature names do not justify empty files.

Project .gitignore files exclude binaries, dependencies, local database files, uploads, logs, credentials and test output. Never commit secrets or alter unrelated Voltx_Power projects. Do not automatically initialize/commit/push, create a PR, discard user changes or reset a database. Preserve approved static frontend branding.

