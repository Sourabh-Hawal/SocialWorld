# Backend foundation

Phase 3, WBS 3.1-3.8, completed 27 October 2026.

The API host and Application layer extend the Phase 2 Domain/Infrastructure solution. The existing InitialAccounts migration and seven-table Identity schema are unchanged. Application defines a database-readiness contract; Infrastructure registers SQL Server, Identity stores and read-only readiness; API owns configuration, HTTP errors, correlation, logging, JWT validation, authorization policies, rate limiting, OpenAPI and health routes.

Production application routes are limited to anonymous health checks:

| Route | Result |
|---|---|
| GET `/api/health/live` | 200 `{ "status": "Healthy" }`; no database call |
| GET `/api/health/ready` | 200 Healthy or 503 Unhealthy after bounded SQL connectivity, migration-history and account-schema reads |

Development maps `/openapi/v1.json` and `/swagger`; production does not. The OpenAPI document defines a bearer scheme and omits security requirements for anonymous health operations. The test assembly supplies temporary controllers only to prove authentication, role policies, validation, error sanitization and status handling; they are not shipped in the API assembly.

Run locally from `SocialWorld_Backend`:

```powershell
dotnet tool restore
dotnet restore SocialWorld.sln --locked-mode
dotnet build SocialWorld.sln --no-restore
.\scripts\Initialize-Development.ps1
dotnet run --project src/SocialWorld.Api --launch-profile https
```

The helper preserves a valid existing development signing key or generates 32 random bytes into .NET user secrets outside the repository. It never prints the key. HTTPS uses `https://localhost:7443`; HTTP redirects to HTTPS. Swagger is `https://localhost:7443/swagger`.

Configuration is validated on startup: a Base64 JWT key with at least 32 bytes, nonblank issuer/audience, exact CORS origins without paths/wildcards/trailing slash, bounded fixed-window limits (120 requests/60 seconds by default), and the guarded LocalDB application connection. Development may use the existing LocalDB default; other environments require an explicit connection setting. The host never applies migrations, creates databases or seeds users.

Bearer validation requires HS256 signature, issuer, audience, expiration and a GUID `sub` claim with 30-second clock skew. Query-string tokens are rejected. Fallback authorization requires authentication; `AdminOnly` and `Moderation` policies use the existing roles. This phase does not issue tokens, implement login/registration, manage active sessions, rotate refresh cookies or enforce CSRF; those belong to Phase 5.

ProblemDetails covers validation, authentication/authorization failures, rate rejection, missing routes/methods and unexpected failures. `instance` contains only the path. Validated `X-Correlation-ID` values are echoed in the response, ProblemDetails `traceId` and safe log properties; invalid values are replaced. Serilog suppresses framework query/authentication/EF noise, logs route templates rather than raw query/body/header values, filters raw exception events and records safe exception types once. API responses and logs exclude test canaries for query, body, bearer, cookie and exception content.

The final Phase 3 run passed locked restore, a zero-warning/zero-error full build, 25 unit tests and 149 integration tests. Integration coverage includes the existing 106 LocalDB persistence cases plus API health/readiness, runtime Identity model/options, strict JWT, role policy, ProblemDetails, correlation, CORS, rate limits, HTTPS, OpenAPI/Swagger environment behavior, secret redaction and startup validation. Machine-readable reports are in `TestResults/phase3/` and the complete command table is in [the execution report](../26-TEST-EXECUTION-REPORT.md).

The next module is Phase 4 Frontend Foundation. It must keep React and React DOM exactly 19.3.0, preserve the static approved logo and connect to the real health endpoints. No account or social business workflow is claimed by this phase.
