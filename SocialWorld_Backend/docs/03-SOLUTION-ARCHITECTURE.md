# Solution architecture

Status: modular monolith design with Phase 2 persistence and Phase 3 HTTP foundation implemented. Domain, Application, Infrastructure, API and two test projects exist; business use cases and frontend remain their owning phases. Current execution evidence is in the [test report](26-TEST-EXECUTION-REPORT.md).

## Responsibilities and dependency direction

The target design assigns business entities, invariants and value objects to SocialWorld.Domain, without EF, ASP.NET or Identity dependencies. SocialWorld.Application references Domain and currently owns the readiness contract; future modules add use cases, contracts, validation and policies. Infrastructure implements SQL persistence and the later token, storage and email adapters; the API references Application and Infrastructure as the composition root. Phase 3 implements host configuration, health, errors, logging, bearer validation and policies; account/social use cases arrive in their approved phases.

Identity persistence types remain in Infrastructure; application use cases receive account identifiers and account abstractions. Avoid generic repositories that duplicate EF Core. Use focused query/persistence interfaces only where they preserve boundaries or testability. No CQRS framework is required initially.

Each module's use case validates input, authorizes the authenticated caller, applies domain rules, uses infrastructure transactions and returns DTOs. Controllers map HTTP requests/responses only. React consumes those DTOs through a shared Axios client and TanStack Query.

## Runtime architecture

```mermaid
flowchart TB
  B[Browser] --> R[React 19.3.0 + TypeScript SPA]
  R -->|HTTPS REST| API[ASP.NET Core 10 API]
  R -->|Authenticated SignalR| HUB[SignalR hubs]
  API --> APP[Application use cases / access policies]
  HUB --> APP
  APP --> D[Domain rules]
  APP --> INF[Infrastructure adapters]
  INF --> DB[(SQL Server: SocialWorldDb)]
  INF --> ID[ASP.NET Core Identity + JWT / refresh tokens]
  ID --> DB
  INF --> MEDIA[Local protected media outside source]
  INF --> MAIL[Development email sink]
  API --> LOG[Serilog redacted logs]
  HUB --> LOG
  MEDIA -->|Authorized delivery only| API
```

## Deployment and module boundaries

One API process and SQL database simplify local operations. Accounts, relationships, content, discovery, communication and moderation are logical modules in the layers. They share transactions where a business operation requires consistency; they must not reach into other modules' internal implementations.

Initially deploy SPA and API behind one HTTPS origin to simplify cookies, CORS and CSRF. Development ports are defined in future launch/Vite configuration, not guessed here. A local Vite proxy is planned to expose /api and /hubs on the browser origin.

## Foundational sequencing

Phase 2 required EF tooling before the Phase 3 API foundation and is complete. Phase 3 adds only the host and cross-cutting runtime foundations; it does not implement account workflows or new schema. Create feature tables in their owning modules. The full future model in the ERD remains proposed.

## Architecture review outcome

Dependencies are acyclic, authentication and account ownership are server concerns, SQL migrations are the schema authority, media access participates in privacy, and persisted messaging/notifications remain authoritative after disconnection. Performance and deployment remain deliberately simple. Node/Git/SQL prerequisites and unverified dependency restores are tracked in [status](25-PROJECT-STATUS.md).
