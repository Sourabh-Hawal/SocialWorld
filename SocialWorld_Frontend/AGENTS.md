# SocialWorld frontend continuation

Read ../SocialWorld_Backend/AGENTS.md and docs/25-PROJECT-STATUS.md, docs/21-WBS.md and the saved master brief. Canonical documentation is in ../SocialWorld_Backend/docs. These projects are under Practice/Practice1 within Voltx_Power.

Use React/DOM exactly 19.3.0, strict TypeScript/Vite, React Router, Axios, TanStack Query, CSS Modules and centralized tokens. No tokens in localStorage, raw user HTML, paid kits or copied branding. Use the project-local Node 24 toolchain.

Phases 0-22 are complete (10 December 2026, 168/168 WBS tasks). Real social features through Explore, Notifications, Messaging, Stories, Reels, Reporting/Moderation, Admin, Security/Performance Hardening, Full Regression and Deployment Preparation are implemented. Phase 22 Release verification passes 85 Vitest tests across 18 files, TypeScript, ESLint and the Vite production build. Access tokens stay in memory. SQL/API integration and Playwright journeys await LocalDB automatic-instance repair after error 50. Vitest runs sequentially with a 20-second timeout. Playwright waits for API/database readiness.

All planned phases 0-22 are complete. Preserve the exact approved static socialworld-approved-logo.png; no motion, hover transforms, sparks, glow or recoloring. Keep accessible responsive controls, real APIs and meaningful tests.
