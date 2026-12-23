# SocialWorld project overview

Status: Phase 2 database foundation, 26 October 2026 (Asia/Calcutta). The SQL Server Identity persistence projects, initial migration and database verification suites are implemented. Backend hosting, frontend foundation and social features follow their owning phases; see the current [status](25-PROJECT-STATUS.md) and [execution evidence](26-TEST-EXECUTION-REPORT.md).

SocialWorld is an original social network for people to share images, discover communities and communicate. It has its own brand and interface. The eventual application includes accounts, profiles, relationships, private content, posts, feeds, reactions, discovery, real-time communication and moderation.

## Scope and delivery

Use a modular monolith: one ASP.NET Core 10 API process, a React 19.3.0 SPA, one SQL Server database named SocialWorldDb, and local protected media storage. Implementation proceeds through the [roadmap](20-PROJECT-ROADMAP.md), one approved module or WBS task per continuation. Every feature must include its applicable database, API, UI, authorization, tests and documentation.

The approved Phase 2 scope covers the seven-table Identity foundation, authoritative EF migration, matching SQL scripts, real LocalDB verification and documentation. Backend and frontend foundations follow in Phases 3 and 4. Proposed endpoints and future social diagrams remain design evidence until their owning modules are implemented.

## MVP and later scope

The working MVP includes branding, responsive navigation, registration/login/logout and password recovery, profiles and image upload, follow/unfollow, protected image posts, feed, likes/comments/saves, user/hashtag search and basic notifications. Privacy and blocking remain before posts in the execution order because backend visibility rules must exist when content is introduced.

Explore, messaging, stories, reels, reporting and administration extend the MVP. Deployment preparation follows hardening and full regression. No recommendation AI, microservices, Redis, Elasticsearch, Kafka or Kubernetes is required initially.

## Roles and success criteria

Visitors can register, sign in and view explicitly public content. Users control their account and permitted content. Moderators review reports and apply scoped moderation. Admins manage authorized administrative operations. All ownership and roles are enforced in the backend.

Success means a reproducible Windows setup using free local development tools, secure handling of private data, understandable code and documentation, passing relevant tests and a real connected frontend/backend/database for every implemented feature.

## Project locations

- Frontend: ../SocialWorld_Frontend relative to the backend root.
- Backend, canonical docs, later database scripts and project scripts: SocialWorld_Backend.
- Branding: SocialWorld_Frontend/public/branding.
- [Current status](25-PROJECT-STATUS.md), [requirements](02-REQUIREMENTS.md), [WBS](21-WBS.md).
