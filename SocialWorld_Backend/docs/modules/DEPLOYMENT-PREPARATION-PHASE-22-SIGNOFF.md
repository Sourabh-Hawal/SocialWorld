# Deployment preparation - Phase 22 sign-off

**Date:** 9 December 2026 (Asia/Calcutta)  
**Scope:** WBS 22.1-22.6  
**Code/schema boundary:** Deployment tooling and production configuration guards are included; no domain feature, EF migration, API route or frontend feature is introduced by this phase.

## Purpose and release posture

This record turns the local SocialWorld application into a reviewable deployment contract. It defines a portable hosting profile, license/cost decision inputs, immutable build contents, HTTPS and secret requirements, migration/backup/restore/rollback procedures, protected media and Data Protection storage rules, clean-machine checks and the operator release sequence. Phase 22 also adds guarded Release publishing/package verification and production-only persistent media/key configuration checks described below.

It does not provision a cloud account, purchase a license, publish a public URL, move user data or claim that the current LocalDB environment is production-ready. The release gate remains conditional until the owner completes the approval fields and the blocked SQL/browser checks are rerun after repairing `(localdb)\MSSQLLocalDB` error 50.

## Hosting, license and cost decision (22.1)

The reference profile is a single ASP.NET Core 10 API and React SPA behind one HTTPS origin and a trusted reverse proxy, backed by production-licensed SQL Server. The first deployment rehearsal uses the Windows Server/IIS shape because it matches the development host and the current local protected-file implementation. The package is portable; no provider, region or public domain is selected by this phase.

| Decision item | Required evidence before production approval |
|---|---|
| API and SPA host | Provider/VM, region, OS/reverse proxy, service identity, TLS termination and WebSocket forwarding |
| SQL Server | Edition/service, license entitlement, version compatibility, backup/recovery model, data residency and capacity limit |
| Protected media | Durable volume or object adapter, encryption at rest, ACL, backup/snapshot policy, retention and restore test |
| Data Protection | Persistent encrypted key-ring location, shared application name/key access for all replicas and recovery test |
| Recovery target | Approved RPO/RTO, maintenance window, monitoring/on-call owner and rollback/forward-fix authority |
| Cost | Monthly estimate for host, SQL, storage/backup, domain/DNS, certificate, email, monitoring and egress; attach provider quote |

SQL Server Developer is limited to non-production development/test. SQL Server Express is not the default production decision; it requires an explicit capacity, availability and license review. A paid managed service or SQL Server Standard/appropriate licensed edition may be selected by the owner after comparing the evidence above. No paid dependency is added to the application.

## Secure build/configuration/HTTPS package (22.2)

The release builder runs the locked restore and Release build commands in [the deployment guide](../19-DEPLOYMENT-GUIDE.md). `scripts/Publish-Production.ps1` produces a framework-dependent Release package by default, rejects output outside the backend workspace, excludes the production template and user-secrets files, and writes a SHA-256 `release-manifest.json`. `scripts/Invoke-ReleaseChecks.ps1` verifies the package manifest, required runtime files, absence of secrets/templates, 13 authoritative migrations and EF model drift. The bundle must contain:

- API `dotnet publish` output and frontend `dist` output;
- reviewed idempotent/upgrade SQL and the migration-head identifier;
- an environment configuration template with secret names only;
- dependency/license report, SBOM if required by the selected host and SHA-256 artifact manifest;
- readiness/liveness and smoke-test instructions.

The bundle must not contain source secrets, JWT/Data Protection keys, `.git`, backups, logs, staging files or user uploads. Start from `src/SocialWorld.Api/appsettings.Production.example.json` as a placeholder-only template; production supplies `ConnectionStrings:SocialWorld`, `Jwt` values, exact HTTPS CORS origins, `Media:Root` outside `wwwroot`, `DataProtection:KeyDirectory` outside the release directory, HTTPS/Kestrel certificate settings and approved rate limits through a secret/configuration store. Startup validation must fail closed for missing JWT signing key, issuer/audience, CORS origin or invalid media limits.

HTTPS terminates at a trusted proxy with HTTP redirect, HSTS outside Development, trusted forwarded headers and SignalR WebSocket upgrade. Swagger is development-only. Verify `GET /api/health/live`, `GET /api/health/ready`, security headers, CORS preflight, authenticated media delivery and both hubs after deployment. A readiness failure removes an instance from traffic; it never runs a reset or destructive migration.

## Migration, backup, restore and rollback rehearsal (22.3)

The current schema is the thirteen authoritative EF migrations ending at `20261201114143_ReportingModeration`, with 36 application tables plus history and 61 NO ACTION foreign keys. Phase 22 adds no migration. For each rehearsal, attach:

1. migration-head and application artifact hash;
2. SQL full/log backup verification and encrypted media/key snapshots;
3. file manifest (relative path, byte length and SHA-256) for the protected media snapshot;
4. migration history, `DBCC CHECKDB` output and bounded media-reference/orphan report;
5. readiness and smoke-journey results with correlation IDs;
6. measured restore time, recovery point and recovery time against the approved RPO/RTO.

Use forward corrective migrations for data-bearing changes. A downgrade is allowed only after review and a verified backup. Restore SQL, media and Data Protection keys from the same recovery point; restoring only one of the three is not a valid recovery. Never run the local destructive reset script against shared or production data.

## Protected storage and operational runbook (22.4)

Configure an absolute `Media:Root` such as `D:\SocialWorldData\media` outside the deployed app and `wwwroot`. The API owns `staging` and `final` below this root. The service identity gets modify access; operators and backup agents use separate least-privilege identities; anonymous/static-file access is denied. Storage keys are generated server-side and remain under the approved `avatars`, `posts` and `stories` prefixes. The API rechecks privacy/block/suspension policy for every media request.

Persist encrypted Data Protection keys outside the release directory and back them up with SQL/media. `DataProtection:KeyDirectory` is wired by infrastructure startup to a `SocialWorld` application key ring; configure the same protected directory/key store across replicas and protect it with the host secret store or equivalent encryption at rest. A key-ring loss invalidates protected cursors and password/email tokens and is a release-blocking recovery failure.

| Event | Operator action | Evidence |
|---|---|---|
| Start/restart | Check disk/ACL/configuration, then liveness and readiness; keep the instance out of traffic until ready | Timestamp, artifact hash, health responses |
| Release | Drain old instance, verify backups, deploy immutable bundle, run reviewed migration, smoke test, then enable traffic | Migration history, smoke output, release decision |
| Media incident | Stop public exposure, preserve SQL/log evidence, do not delete rows/files, compare manifest and ACLs, restore the matching snapshot if needed | Trace IDs, manifest diff, restore record |
| SQL incident | Remove instance from traffic, preserve logs, use backup/forward-fix runbook; never reset shared data | Incident ID, DB backup/check output |
| Capacity/abuse | Monitor SQL health, disk, media growth, 429s, request latency and SignalR reconnects; tune approved limits through config review | Dashboard/alert snapshot, change approval |

## Clean-machine and release checks (22.5)

The clean-machine check is performed on a machine with no repository checkout or developer secrets:

- install the approved .NET 10 runtime/hosting bundle, SQL Server production edition/service and trusted certificate;
- copy only the immutable API/SPA package and apply host configuration through the secret store;
- verify the API identity can read the package and write logs/media/Data Protection keys but cannot write the package or access unrelated paths;
- apply the reviewed migration to an empty staging database, verify migration history and run `DBCC CHECKDB`;
- verify liveness/readiness, HTTPS redirect/HSTS/security headers, CORS, protected media, login/logout/refresh, SignalR reconnect and one representative post/story/reel journey;
- verify a backup, isolated restore, media hash manifest and rollback/forward-fix rehearsal;
- capture logs without tokens, password data, private report descriptions or raw uploads.

The guarded `scripts/Backup-SocialWorldDatabase.ps1` creates a `COPY_ONLY` checksum SQL backup after validating the server, database and `.bak` path. Restore only into an isolated rehearsal database and pair the backup with protected-media and Data Protection-key snapshots. The final SQL/API and Playwright gates currently remain blocked by LocalDB automatic-instance error 50. They must be rerun after repair; this documentation does not mark those environment checks as passed.

## Phase 22 release gate (22.6)

| Gate | Status / owner evidence |
|---|---|
| Hosting/provider, license and cost approval | Pending owner selection and quote |
| Locked Release API/SPA package and artifact hashes | Procedure documented; attach clean-machine output |
| HTTPS, secret/configuration and proxy review | Procedure documented; attach host review |
| Migration/backup/restore/rollback rehearsal | Procedure documented; attach isolated rehearsal evidence |
| Protected media and Data Protection key restore | Procedure documented; attach manifest and restore evidence |
| Clean-machine smoke and health checks | Pending execution on approved host |
| Full SQL/API regression and Playwright journeys | **Passed 10 December 2026** after LocalDB repair: 346 integration cases and 13 Chromium journeys pass; pending migrations applied to `SocialWorldDb` after a verified backup |
| Live NuGet advisories | **Open pre-production gate:** `NU1902` (`GHSA-47j5-f64q-w7xc`) and `NU1903` (`GHSA-jhxf-6qff-p2jg`) must be patched before go-live |
| Final release approval | Pending owner, date, artifact hash and RPO/RTO |

### Approval record

- Hosting/provider and region: `________________________________________`
- SQL edition/service and license evidence: `_____________________________`
- Artifact/hash: `________________________________________________________`
- Backup timestamp and restore rehearsal ID: `____________________________`
- Approved RPO/RTO: `_____________________________________________________`
- Release owner: `________________________` Date: `_______________________`
- Security/operations reviewer: `____________` Date: `___________________`
- Deployment decision: `[ ] approved   [ ] hold   [ ] rollback/forward-fix required`

## Scope and traceability

This sign-off covers WBS 22.1-22.6 and links to [19-DEPLOYMENT-GUIDE](../19-DEPLOYMENT-GUIDE.md), [file storage design](../10-FILE-STORAGE-DESIGN.md), [database scripts guide](../07-DATABASE-SCRIPTS-GUIDE.md), [Phase 21 execution report](../26-TEST-EXECUTION-REPORT.md), [project status](../25-PROJECT-STATUS.md) and [decision log](../24-DECISION-LOG.md). It preserves the mandated ASP.NET Core 10/SQL Server/React 19.3.0 stack, the 63-path OpenAPI contract, thirteen authoritative migrations and existing project data.
