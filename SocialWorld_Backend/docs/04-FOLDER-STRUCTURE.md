# Folder structure

Updated 27 October 2026, Asia/Calcutta. SocialWorld uses the two user-selected sibling folders. Canonical documentation, SQL and tooling stay inside SocialWorld_Backend because Voltx_Power also contains unrelated applications.

## Phase 2 layout

The six-project solution, SQL artifacts and API host are present. Phases 2 and 3 are complete: SocialWorldDb is installed, 174 tests pass and the model has no pending changes. Detailed verification is in the [test report](26-TEST-EXECUTION-REPORT.md). The frontend remains Phase 4 and account workflows remain Phase 5.

```text
Voltx_Power/
  SocialWorld_Backend/
    README.md
    AGENTS.md
    .gitignore
    global.json                         SDK 10.0.400, no roll-forward
    Directory.Build.props               C# 14, warnings as errors, package locks
    NuGet.Config
    .config/dotnet-tools.json            local dotnet-ef 10.0.13
    SocialWorld.sln
    src/
      SocialWorld.Domain/
        Accounts/SystemRoles.cs
      SocialWorld.Infrastructure/
        Identity/ApplicationUser.cs
        Persistence/
          SocialWorldDbContext.cs
          SqlServerConfiguration.cs
          DesignTimeSocialWorldDbContextFactory.cs
          Configurations/
          Migrations/                   authoritative EF migration + snapshot
      SocialWorld.Application/          Phase 3 readiness contract; future use cases by module
      SocialWorld.Api/                  Phase 3 host, health, errors, security and OpenAPI
    tests/
      SocialWorld.UnitTests/
      SocialWorld.IntegrationTests/
    database/
      01-create-database.sql
      02-full-schema.sql                generated migration installation SQL
      03-seed-roles.sql
      04-seed-development-data.sql       explicitly deferred account data
      05-useful-queries.sql
      06-reset-local-database.sql        manual, guarded, never automatic
      README.md
      migrations/                       generated migration review SQL
      reference/
        tables/
        primary-keys/
        foreign-keys/
        indexes/
        constraints/
    docs/
      00-BRANDING.md ... 27-CHANGELOG.md
      MASTER-DEVELOPMENT-BRIEF.md
      CONTINUATION-HANDOFF.md
      modules/DATABASE-FOUNDATION.md
      modules/BACKEND-FOUNDATION.md
    scripts/                            only when a purposeful helper is needed
  SocialWorld_Frontend/
    README.md
    AGENTS.md
    .gitignore
    public/branding/
      socialworld-approved-logo.png
      approved-logo.json
      socialworld-logo.svg
      socialworld-logo-light.svg
      socialworld-logo-dark.svg
      socialworld-icon.svg
      socialworld-favicon.svg
      legacy-phase1/
      tokens.css
    design/brand-preview.html
    src/components/branding/
      SocialWorldLogo.tsx
      SocialWorldLogo.module.css
      index.ts
      README.md
    package.json                        proposed Phase 4
    package-lock.json                   proposed Phase 4
```

Each existing .NET project has a packages.lock.json. Restore in locked mode when verifying reproducibility. bin/, obj/, local database files, test output, credentials and uploads are not source artifacts. Future feature directories are added only when needed.

## Frontend and future paths

The static approved branding component/specimen remain the current frontend work. Phase 2 does not modify them. Current SVG names wrap the approved raster image; five historical vector assets are preserved under legacy-phase1/. No React application, routes, login or registration screens are implied.

Phase 4 will add the necessary api/, features/, hooks/, layouts/, pages/, routes/, services/, types/, utils/, styles/ and tests/ directories under frontend src/. A global store is optional.

From SocialWorld_Backend, frontend assets are under ../SocialWorld_Frontend. From docs/, use ../../SocialWorld_Frontend. There are no SocialWorld project files in the shared Voltx_Power root, and no combined Git repository is assumed.

EF source migrations remain in Infrastructure/Persistence/Migrations; database/migrations contains generated SQL for review. Reference scripts describe the same implemented schema rather than a second independently maintained installation definition.

