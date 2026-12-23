# Project roadmap

Phases 0-22 (168 of 168 WBS tasks) are complete as of 10 December 2026 (Asia/Calcutta), including Phase 18 Reporting/Moderation, Phase 19 Admin, Phase 20 Security/Performance Hardening, Phase 21 Full Regression, and Phase 22 Deployment Preparation. Estimates are engineering effort, not promised dates.

| Phase | Workstream | Dependency | Exit gate |
|---|---|---|---|
| 0 | Requirements | None | Reviewed planning and real SVG assets; prerequisite limits recorded |
| 1 | Architecture and branding | Phase 0 | Reviewed planning and real SVG assets; prerequisite limits recorded |
| 2 | Database foundation, complete | Phase 1 | Installed SQL account migration, matching scripts/history and passing real LocalDB integrity tests |
| 3 | Backend foundation, complete | Phase 2 | API host/health/OpenAPI/errors and foundation tests |
| 4 | Frontend foundation, complete | Phase 3 | Exact React lockfile, accessible shell and real API integration |
| 5 | Authentication, complete | Phases 2â€“4 | Applicable database/API/UI/security/tests/docs complete |
| 6 | Profiles, complete | Phase 5 | Applicable database/API/UI/security/tests/docs complete |
| 7 | Follow system, complete | Phase 6 | Applicable database/API/UI/security/tests/docs complete |
| 8 | Privacy and blocking, complete | Phase 7 | Applicable database/API/UI/security/tests/docs complete |
| 9 | Posts and media, complete | Phases 6â€“8 | Applicable database/API/UI/security/tests/docs complete |
| 10 | Home feed, complete | Phase 9 | Applicable database/API/UI/security/tests/docs complete |
| 11 | Likes comments saves, complete | Phase 10 | Applicable database/API/UI/security/tests/docs complete |
| 12 | Hashtags and search, complete | Phase 11 | Applicable database/API/UI/security/tests/docs complete |
| 13 | Explore, complete | Phase 12 | Applicable database/API/UI/security/tests/docs complete |
| 14 | Notifications, complete | Earlier social modules | Applicable database/API/UI/security/tests/docs complete |
| 15 | Messaging, complete | Auth/profiles/privacy/notifications | Applicable database/API/UI/security/tests/docs complete |
| 16 | Stories | Media foundation | Applicable database/API/UI/security/tests/docs complete |
| 17 | Reels and videos | Media foundation | Applicable database/API/UI/security/tests/docs complete |
| 18 | Reporting and moderation | Phase 17 | Applicable database/API/UI/security/tests/docs complete |
| 19 | Admin | Phase 18 | Applicable database/API/UI/security/tests/docs complete |
| 20 | Security/performance hardening | All implemented modules | Observed security/performance/accessibility defects resolved |
| 21 | Full regression | All implemented modules | Full regression evidence and release acceptance |
| 22 | Deployment preparation | All implemented modules | Verified runbook/restore/migration/cost/licensing |

## Dependency refinements

Phase 2 may create only minimal Domain/Infrastructure projects and EF design-time tooling to generate authoritative migrations before the full backend foundation in Phase 3. Identity/account baseline comes first; later feature tables enter migrations with their module. The full conceptual ERD remains proposed.

Privacy/blocking stays before posts despite the MVP appendix listing it later. Explore precedes notifications and messaging in the prescribed order. Phase 15 adds canonical direct conversations, protected message history, read receipts, Kind 8 message notifications and authorized message SignalR delivery. Phase 7 persists minimal UserSettings.IsPrivate for private requests (completed 12 November 2026 with a minimal private-account switch); Phase 8 adds preferences/privacy UI/blocks. Account settings are distributed across auth/profile/privacy/notification modules.

The MVP social foundation now includes direct messaging after Phase 15 while respecting prerequisites. The selected SQL Server LocalDB instance, locked backend dependencies and project-local Node 24 frontend toolchain are verified. Git remains unavailable on the current PATH. Production hosting/budget is undecided. Phase 3 deliberately leaves token issuance and account workflows for Phase 5.

See [WBS](21-WBS.md) and [status](25-PROJECT-STATUS.md).

