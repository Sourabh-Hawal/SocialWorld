# SocialWorld frontend

![Approved static SocialWorld logo](public/branding/socialworld-approved-logo.png)

Use this directory for the SocialWorld React 19.3.0 + TypeScript application. The Vite application includes real authentication/session recovery, profiles, follows, privacy/settings, protected image posts, the home feed, reactions, comments/replies, private saved posts and submitted people/hashtag/public-post search. Linked hashtag pages share the protected post cards. Responsive navigation and accessible static branding use the established tokens and components.

- [Local light/dark brand specimen](design/brand-preview.html)
- [Brand assets](public/branding/)
- [Brand guidelines](../SocialWorld_Backend/docs/00-BRANDING.md)
- [Canonical project status](../SocialWorld_Backend/docs/25-PROJECT-STATUS.md)
- [Roadmap and WBS](../SocialWorld_Backend/docs/21-WBS.md)
- [Frontend architecture](../SocialWorld_Backend/docs/11-FRONTEND-ARCHITECTURE.md)
- [Windows prerequisites](../SocialWorld_Backend/docs/13-LOCAL-SETUP-GUIDE.md)

React and React DOM are exactly 19.3.0; never downgrade without explicit approval. Use Node 24.22.1 LTS (`.nvmrc`) and npm 11.19.1. The project keeps a reproducible `package-lock.json`; run `npm ci`. If the machine's default Node is older, prepend `.tools/node-v24.22.1-win-x64` to `PATH` or activate the `.nvmrc` version before running npm commands.

## Local frontend workflow

```powershell
npm ci
npm run build
npm test
npm run dev
```

For a deployable static bundle, use `npm run build:release`. It runs the locked
TypeScript/Vite build and then verifies that `dist/` contains `index.html`, no
source maps or source/secret files, and a sorted SHA-256 manifest at
`dist/release-manifest.sha256`. The release check rejects an absolute
`VITE_API_BASE_URL` that uses HTTP or embeds credentials; same-origin `/api` is
the default. Values prefixed with `VITE_` are compiled into public browser code,
so never place credentials, signing keys, or connection strings in them.

The Vite development server runs at `http://localhost:5173` and proxies `/api` to the backend HTTPS host at `https://localhost:7443`. Start the backend development host first. `VITE_API_BASE_URL` may override the API base path for a reviewed environment. Access tokens stay in memory; refresh uses the protected cookie. No credentials or tokens are stored in localStorage.

Use the project-local Node 24 runtime for `npm run build`, `npm test`, `npm run lint` and `npx playwright test --workers=1`. Playwright waits for API/database readiness and exercises the real Development API, SQL database and media storage. Browser fixtures create fictional accounts/posts; SQL integration fixtures use isolated databases. Current counts and outcomes are in the canonical [execution report](../SocialWorld_Backend/docs/26-TEST-EXECUTION-REPORT.md). NEXT PHASE continues one whole phase and stops after its verification and documentation.

Use [SocialWorldLogo](src/components/branding/README.md) for screen integration. The supplied PNG is unchanged and all logo views are static. The previous S/orbit assets are preserved in public/branding/legacy-phase1.
