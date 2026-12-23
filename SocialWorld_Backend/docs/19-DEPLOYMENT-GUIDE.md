# Deployment preparation

Status: Phase 22 preparation baseline documented (9 December 2026). Current scope is Windows local development; no site is registered, pushed, published or deployed.

A release requires a stable connected application, passing module/regression checks, reviewed security/accessibility, reproducible npm/dotnet restores and tested migration/storage/backup procedures. Phase 22 prepares the runbook; actual hosting choices and public deployment require their own user direction.

Prefer a single HTTPS origin for SPA and API, a supported SQL Server environment, protected media root and environment-specific secrets. Configure SPA route fallback, allowed origins, secure headers, JWT issuer/audience/keys, refresh cookies, upload limits, trusted proxy behavior and separate readiness/liveness. User uploads and secrets never enter the deployment archive.

Review migration SQL before rollout, back up data, apply one authoritative migration path, verify history and health, then run smoke journeys. Document rollback/forward-fix and rehearse restore; filesystem/media consistency needs its own backup plan. Never run the local destructive reset script outside an explicitly approved local environment.

Free local development does not mean free production hosting. SQL Server Developer is licensed for non-production development/test only. SQL Server Express may suit permitted smaller production workloads within its constraints; verify current license/capacity before choosing it. Public hosting may incur compute, SQL licensing/service, storage, egress, domain, email, certificate/operations and monitoring costs.

Sites/Cloudflare hosting is not selected for this ASP.NET/SQL Server local project and would not host the .NET backend directly. Preserve the user's required stack and destinations. The initial design specimen is a local file, not an application deployment.

## Phase 22 deployment-preparation baseline (9 December 2026)

Phase 22 records a portable deployment contract and an operational rehearsal plan. It does not provision a host, publish a public site, change application source, add a migration or select a paid vendor. The release remains blocked until the environment gates and the owner approvals in [the Phase 22 sign-off](modules/DEPLOYMENT-PREPARATION-PHASE-22-SIGNOFF.md) are satisfied.

### Hosting, licensing and cost decision

The reference deployment is one ASP.NET Core API process and the built React SPA behind one HTTPS origin and a reverse proxy. The API remains the authority for authentication, privacy, media access, SignalR and health checks. SQL Server remains the database. The first production-shaped rehearsal should use a Windows Server/IIS reverse-proxy profile because it matches the current Windows development and local protected-file implementation; the application package must remain portable so an approved reverse proxy or container host can be substituted later. No cloud account or public domain is selected by this phase.

| Area | Phase 22 decision and boundary |
|---|---|
| API/runtime | ASP.NET Core 10 runtime on the approved host; publish a Release, framework-dependent package unless the owner approves a self-contained package. The host identity may read the API package and write only configured logs/media/key directories. |
| SPA | Build `SocialWorld_Frontend` once with the approved Node 24 toolchain and serve the resulting static files from the same HTTPS origin or an owner-approved static host. The API CORS allow-list must contain exact HTTPS origins. |
| SQL Server | Developer edition remains local development/test only. A production environment must use a licensed SQL Server edition or an owner-approved managed SQL Server service; Express is acceptable only after confirming workload, database-size, availability and backup limits. |
| .NET/React/dependencies | Keep the mandated .NET 10/C# 14 and React/DOM 19.3.0 stack. Re-run locked restores and record the dependency/license report; do not add a paid dependency to close this phase. |
| Required cost categories | Host/VM or managed app service, SQL licensing/service, Windows/IIS or reverse-proxy operations, domain/DNS, TLS certificate, protected media storage and backup, email delivery, monitoring/log retention, bandwidth/egress and on-call/recovery time. Exact prices are provider-, region- and volume-dependent and require a separate owner quote. |
| Out of scope | Public DNS, cloud account creation, payment, production data transfer and final capacity/SLA selection. These require explicit owner direction after this portable baseline is accepted. |

The decision preserves the current stack and lets the owner compare a Windows/IIS + licensed SQL Server deployment with a managed SQL Server/reverse-proxy variant without changing API contracts or schema. The production choice must be recorded with the provider, region, data residency, retention, RPO/RTO, monthly estimate and license evidence before go-live.

### Secure build and HTTPS packaging

Build on a clean, approved machine with locked inputs and retain a hash of each release artifact. The repository provides the guarded API publisher and package checker; use the frontend commands separately because the SPA is a sibling project:

```powershell
dotnet tool restore
dotnet restore SocialWorld.sln --locked-mode
dotnet build SocialWorld.sln --configuration Release --no-restore
& .\scripts\Publish-Production.ps1 -OutputPath .\artifacts\socialworld-api -CleanOutput
& .\scripts\Invoke-ReleaseChecks.ps1 -PackagePath .\artifacts\socialworld-api

Set-Location ..\SocialWorld_Frontend
npm ci
npm run build
```

The release bundle contains the API publish output, the frontend `dist` output, reviewed migration SQL, a configuration template, dependency/license evidence, an artifact hash manifest and this runbook. It excludes `.git`, source secrets, `appsettings.*.local.json`, JWT keys, Data Protection keys, database backups, logs, staging files and user media. Build output is promoted immutably; do not edit a published file on the host.

Production configuration is supplied by the host secret store or protected environment variables. Start from `src/SocialWorld.Api/appsettings.Production.example.json` without copying its placeholder values. At minimum, set `ConnectionStrings__SocialWorld`, `Jwt__Issuer`, `Jwt__Audience`, a randomly generated Base64 `Jwt__SigningKey` containing at least 32 bytes, exact `Cors__AllowedOrigins__*` HTTPS origins, `Media__Root` outside `wwwroot`, `DataProtection__KeyDirectory` outside the release directory, `Http__HttpsPort`, certificate settings and the approved rate-limit/logging values. Validate configuration at startup and fail closed when a required secret or origin is missing. Use a dedicated service identity; do not run the API as an interactive administrator.

Terminate HTTPS only at a trusted proxy/load balancer, forward WebSocket upgrades for `/hubs/notifications` and `/hubs/messages`, restrict trusted proxy addresses, and redirect HTTP to HTTPS. Install and rotate a certificate before expiry, keep HSTS enabled outside Development and verify the security headers from the public origin. Keep Swagger/OpenAPI development-only unless a separately authenticated, owner-approved staging surface is required. Liveness and readiness are separate checks: `/api/health/live` verifies process availability, while `/api/health/ready` verifies SQL readiness. A failed readiness check must remove the instance from traffic rather than trigger an automatic schema reset.

### Migration, backup, restore and rollback rehearsal

The thirteen existing EF migrations remain authoritative and no Phase 22 migration is added. Before each release:

1. Identify the exact migration head and application artifact version; review the generated idempotent SQL and migration history on a staging copy.
2. Take and verify an encrypted SQL full backup (plus log backup where recovery model permits), a protected-media snapshot, the Data Protection key backup and a manifest containing file paths, lengths and SHA-256 hashes. Store copies in separate failure domains.
3. Apply the reviewed migration path with a deployment identity that has only the required schema permissions. Do not run the local destructive reset script. Record start/end time, migration history and the release hash.
4. Run `DBCC CHECKDB` on the restored rehearsal database, verify all referenced `MediaAssets` have a finalized file and inspect bounded orphan/staging reports. Never print account secrets, token values or private report text in evidence.
5. Exercise readiness, login/session revocation, one protected media read, one SignalR connection and the required smoke journeys. Preserve the trace/correlation IDs and timings.

Rollback is a release decision, not an automatic `Down` migration. If the schema is backward-compatible, stop traffic, restore the previous API/SPA artifact and keep the forward schema. For a data-bearing or incompatible migration, stop traffic and restore the verified SQL backup and matching media/key snapshot to a clean target, or ship an additive forward-fix after review. Rehearse both paths on an isolated copy and record measured RPO/RTO. A media-only restore is invalid when SQL references are newer than the files; restore the database, media and Data Protection keys as one consistent recovery point.

### Protected storage and operator runbook

Set `Media:Root` to a dedicated absolute directory outside the deployed application and outside `wwwroot`, for example `D:\SocialWorldData\media`. The implementation creates `staging` and `final` areas below that root and accepts only server-generated `avatars/{32-hex}/{32-hex}`, `posts/{32-hex}/{32-hex}` and `stories/{32-hex}/{32-hex}` keys. Grant the API service identity modify access to this root, grant operators backup/read access through a separate group, and grant the web/static host no direct public mapping. Do not expose the directory through IIS static-file rules, a CDN origin or a guessed URL; media is served only through the authenticated API ACL.

Persist ASP.NET Core Data Protection keys outside the release directory and back them up with the database. The production configuration exposes `DataProtection:KeyDirectory`; the infrastructure startup wiring persists the `SocialWorld` key ring there. Share the same protected key ring and application name across API replicas; protect the key ring with the host secret store or an equivalent encryption-at-rest mechanism. Losing or silently regenerating these keys invalidates protected cursors and email/password tokens and can break multi-instance operation.

Use the following operator sequence for a normal release: announce a bounded maintenance window; verify backup freshness and free space; drain the old instance; deploy the immutable API/SPA bundle; apply only the reviewed migration; verify key/media roots and ACLs; start the service; check liveness/readiness, headers, CORS and one authenticated media request; run smoke journeys; monitor error rate, 429s, SQL health, disk growth and SignalR reconnects; then record the artifact hash and release decision. The guarded `scripts/Backup-SocialWorldDatabase.ps1` creates a `COPY_ONLY` checksum backup and refuses unsafe database/path values; restore it only into an isolated rehearsal database. For incidents, first remove the unhealthy instance from traffic, preserve logs/correlation IDs, avoid deleting media or SQL rows, and follow the rehearsed restore/forward-fix path.

See [the Phase 22 sign-off and checklists](modules/DEPLOYMENT-PREPARATION-PHASE-22-SIGNOFF.md) for the clean-machine evidence table, storage/backup manifest and release approval fields.
