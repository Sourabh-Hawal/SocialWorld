# Phase 15 Messaging sign-off

Phase 15 Messaging is complete as of 24 November 2026 (Asia/Calcutta). WBS 15.1–15.7 are complete. The implementation adds direct one-to-one conversations while keeping the member model extensible for future groups.

## Delivered behavior

- `Conversations`, `ConversationMembers`, `Messages` and `MessageReadReceipts` are added by EF migration `20261123115144_DirectMessaging`.
- Direct pairs use a canonical SHA-256 pair key and a unique filtered index. Membership, sender membership, active-account, suspension/deletion and bidirectional block checks are enforced before reads and writes.
- Message bodies are trimmed plain text from 1–4000 UTF-16 units. Client message GUIDs are unique per conversation/sender, so retries return the original message. History and conversation lists use newest-first protected keyset cursors bound to account, resource and limit.
- `GET/POST /api/conversations`, `GET/POST /api/conversations/{id}/messages`, and `PUT /api/messages/{id}/read` are implemented. Read receipts are idempotent and unread projections are recipient scoped.
- Message notifications are written in the message transaction as Kind 8 with `MessageId`; `/hubs/messages` is authorized, membership-aware and persist-first. JWT query-token support covers SignalR reconnect handshakes.
- `/messages` and `/messages/:conversationId` provide conversation list, history, unread/read state, retry-safe sends, plain-text rendering and loading/error/empty/retry states. The SignalR client reconnects automatically and falls back to refresh polling. Profiles and notifications link into messaging.

## Verification

| Check | Result |
|---|---|
| `dotnet build SocialWorld.sln --no-restore` | Pass, 0 warnings and 0 errors |
| Unit tests | **204 passed**, 0 failed, 0 skipped |
| Full LocalDB SQL/API suite, EF and generated-script paths | **329 passed**, 0 failed, 0 skipped |
| `dotnet ef migrations has-pending-model-changes` | No pending model changes |
| Live LocalDB catalog | 10 migrations; 29 application tables plus history; 47 NO ACTION foreign keys |
| Frontend Vitest | **75 passed** in 13 files |
| Frontend TypeScript, ESLint and Vite build | Pass; Vite reports only existing third-party annotation/chunk-size warnings |
| Playwright full suite (`--workers=1`) | **12 passed**, 0 failed, 0 skipped, including messaging |

The migration was applied additively to the configured local `SocialWorldDb`; no reset or data deletion was used. The generated full and incremental SQL scripts were regenerated and both installation paths are covered by the integration suite. The browser harness uses the built API (`dotnet run --no-build`) and waits for the normal readiness endpoint.

## Contract and privacy notes

Message notifications expose only to their recipient and are filtered when the conversation becomes inaccessible. SignalR delivery is best-effort after commit; SQL history is authoritative after reconnect. Data Protection keys must remain persisted/shared in a multi-instance deployment. Group conversations, attachments, reactions, search and moderation remain future work.

Phase 16 Stories is the next approved boundary. Stop here until the user starts the next phase.
