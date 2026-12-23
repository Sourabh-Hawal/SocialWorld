# Frontend architecture and UI proposal

Status: Phase 4 frontend foundation complete on 29 October 2026. The delivered application shell is in `SocialWorld_Frontend`; future authentication and product modules continue from this foundation.

## Structure and state

React and React DOM must be exactly 19.3.0 with compatible React 19 definitions, TypeScript strict mode, Vite, React Router, Axios and TanStack Query. Feature folders contain only components/pages/hooks/API/types/utils/tests that the implemented feature needs. Functional components stay small; avoid any, duplicated DTOs and unnecessary global state.

A shared Axios client owns base URL, credentials and controlled API errors. Feature API functions are outside components. TanStack Query owns server caching and invalidation; components handle local interaction state. Authentication/session bootstrap and bearer handling enter Phase 5. Clear query data and object URLs on logout to avoid a subsequent account seeing stale content.

## Navigation and states

Desktop: branded header, compact left navigation, central bounded content and an optional suggestions column. Mobile: branded top header, scrolling content, bottom primary navigation, full-width dialogs. Keep keyboard navigation and focus behavior deliberate. Responsive breakpoints are layout-driven; start with single column below 48rem and adapt at 72rem.

Public account/recovery routes and protected application routes use React Router. Routes with private data render only after session bootstrap resolves. Unauthorized server responses remain authoritative even if the route guard passes.

Create only needed accessible components: Button, labeled Input, Card, Avatar, loading/empty/error state, Toast and Tabs. Dialogs require focus trapping/restoration, escape handling and accessible naming. Forms show field and summary errors without hiding labels. Infinite scroll retains a keyboard-accessible Load more control.

## Design proposal

Use the [brand](00-BRANDING.md) tokens, a restrained indigo/teal palette, generous whitespace, 4px spacing scale and rounded 12–16px content surfaces. Login/register present the SocialWorld wordmark, persistent labels and clear recovery/navigation actions. The application header uses the wordmark; narrow navigation uses the icon. Post cards have author identity, media, caption and explicit actions without overcrowding. Future pages honor original layouts rather than copying another product's pixels.

Light/dark/system preferences use centralized CSS custom properties with CSS Modules for component scope. Public branding/tokens.css is the Phase 1 token source; application styling imports or references it in Phase 4 so values remain centralized. Static design preview uses the same file.

Inter is a proposed self-hosted free font; until it is bundled with its OFL license use system sans-serif fallback. Lucide icons are a proposed free source, verified/pinned before installation. Use visible text when a symbol alone is ambiguous.

## Testing and availability

Vitest/React Testing Library verify the Phase 4 shell and health state; Playwright validates the connected Vite proxy/backend health journey. Exact dependency pins and package-lock.json are checked in. Build, lint, unit and dependency audit checks pass with Node 24.22.1/npm 11.19.1. Authentication and later connected journeys add coverage in their own modules.

## Approved static logo enhancement (2026-10-15)

Use src/components/branding/SocialWorldLogo.tsx with its CSS Module and exported props. size selects fixed proportional presets, showText=false selects the genuine S viewport, alt handles decorative/named usage, and assetBasePath supports a deployment subpath. PNG dimensions are 169x111, icon viewport84x82; intrinsic attributes reserve layout. Full-image width never exceeds 169px in presets.

All future login/register/landing/loading/header/sidebar placements stay static; no animation modes or effects are supported. The favicon is static. Keep the original backing on dark surfaces rather than recoloring the image. The Phase 4 application now consumes the bounded component; authentication screens remain Phase 5. React 19.3 build/type checks pass with the locked project toolchain.
