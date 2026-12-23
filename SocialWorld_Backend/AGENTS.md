# SocialWorld project continuation

Current checkpoint (10 December 2026): read docs/25-PROJECT-STATUS.md and docs/21-WBS.md first. All planned phases 0-22 are complete, with 168/168 WBS tasks finished. Do not recreate the solution or reset the database.

Read docs/25-PROJECT-STATUS.md, docs/21-WBS.md, docs/MASTER-DEVELOPMENT-BRIEF.md and relevant requirements before work. The actual roots are Practice/Practice1/SocialWorld_Backend and adjacent ../SocialWorld_Frontend within Voltx_Power. Backend/docs/database/scripts are here. Do not touch neighboring projects.

Mandatory stack: ASP.NET Core 10, C# 14, EF Core 10, SQL Server SocialWorldDb, React/DOM exactly 19.3.0, TypeScript. No downgrade, database replacement or paid dependency without explicit user direction. Use project-local Node 24.22.1 and the existing SDK pin.

Each continuation completes one approved whole phase: explain scope, implement, verify, update WBS/status/changelog/test report/module note/handoff, then stop. Current user instructions take priority over historical one-task checkpoints. Phase 18 adds typed Reports, ModerationActions and AuditLogs, confidential report submission and Moderator/Admin queue/action APIs, transactional audit rows, post/comment content removal, report dialogs and the `/moderation/reports` UI. Phase 19 adds Admin-only statistics/account search, protected suspension/reactivation, session revocation, audit events and the `/admin` UI. Phase 20 adds scoped auth/media rate limits, validated settings, API security headers/CSP, upload/URL guards and focused security tests. Phase 21 runs the full regression inventory and records the LocalDB gate. Thirteen migrations define 36 application tables plus history and 61 foreign keys; OpenAPI has 63 paths. Backend/frontend build, unit and Vitest checks pass; SQL/API/browser tests await LocalDB automatic-instance repair after error 50.

EF migrations own SQL schema. Never expose private media through public static URLs. Never commit secrets/uploads or fabricate test results. No automatic push/PR/destructive Git/database operations. Reset SQL requires explicit local-only authorization. Preserve earlier phases, data and migrations; do not reopen completed behavior unless a concrete regression requires it. Respect current user instructions above saved project guidance.

Approved branding: supplied static blue/cyan/orange S PNG and unchanged navy/bright-blue wordmark. No logo animation, effects, redesign or recoloring.
