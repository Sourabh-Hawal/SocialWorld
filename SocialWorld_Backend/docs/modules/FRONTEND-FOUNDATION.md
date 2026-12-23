# Frontend foundation module

Status: complete on 29 October 2026 (Asia/Calcutta). This module covers WBS 4.1-4.8 and stops before Phase 5 authentication.

## Delivered

The user-selected `SocialWorld_Frontend` folder now contains a strict TypeScript/Vite application with React and React DOM exactly 19.3.0. The shell uses React Router, TanStack Query, Axios, CSS Modules and the shared brand token file. It provides:

- responsive header, sidebar and mobile navigation;
- static approved SocialWorld logo integration;
- system/light/dark theme selection using the centralized tokens;
- recoverable application error boundary;
- home, system health and not-found routes;
- real `/api/health/live` and `/api/health/ready` API calls through the Vite proxy;
- loading, healthy, unhealthy and request-error states;
- Vitest/React Testing Library tests and a Playwright smoke spec.

Readiness follows the backend contract: HTTP 200 represents a healthy response and HTTP 503 represents an unhealthy dependency result. Both are validated as the documented health payload. Unexpected response codes or malformed payloads are surfaced as errors.

## Important paths

- `SocialWorld_Frontend/package.json` and `package-lock.json`: exact dependency and script definitions.
- `SocialWorld_Frontend/src/app/App.tsx`: providers and routes.
- `SocialWorld_Frontend/src/components/layout/AppLayout.tsx`: responsive application shell.
- `SocialWorld_Frontend/src/features/health/`: API contract and readiness view.
- `SocialWorld_Frontend/src/components/branding/`: bounded static logo component.
- `SocialWorld_Frontend/src/test/`: Vitest/RTL checks.
- `SocialWorld_Frontend/src/e2e/`: Playwright smoke check.

## Verification

Using the project-local Node 24.22.1/npm 11.19.1 runtime:

- `npm ci --ignore-scripts` passed;
- `npm run build` passed;
- `npm test` passed with 2 tests;
- `npm run lint` passed with no findings;
- `npm audit --omit=optional` reported zero vulnerabilities.

The Playwright smoke spec called the backend health endpoint through the Vite development proxy and rendered the shell successfully. Its connected run passed with one Chromium test and observed the backend's documented HTTP 503 readiness response.

## Boundaries

The approved logo is static and its original PNG is unchanged. No token is stored in localStorage. Registration, login, session/refresh, account recovery, profiles, feed and social workflows are Phase 5 or later work. The existing Phase 2 SQL schema and Phase 3 backend behavior were not changed by this module.
