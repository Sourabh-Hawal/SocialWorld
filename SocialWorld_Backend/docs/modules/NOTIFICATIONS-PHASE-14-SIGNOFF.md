# Notifications phase 14 sign off

Phase 14 completed on 23 November 2026, Asia/Calcutta. WBS 14.1-14.7 covers the Notifications schema (without MessageId), transaction-consistent social producers, list/read/unread API, authorized SignalR hub, notification UI, recipient/privacy coverage and final records.

## Schema

Migration `20261123080950_Notifications` adds `Notifications` with Id, RecipientId, ActorId, Kind (1-7), PostId, CommentId, IsRead and CreatedAtUtc. MessageId is intentionally omitted until Phase 15. Index `IX_Notifications_RecipientId_IsRead_CreatedAtUtc_Id` supports unread and newest-first paging. FKs use NO ACTION. Nine migrations now define 25 application tables plus history and 39 NO ACTION foreign keys. SocialWorldDb was updated additively without a reset. [ADR-022](../24-DECISION-LOG.md) records Kind values and delivery rules.

## Producers and privacy

Follow, follow-request, follow-approved, post-like, comment, reply and post-tag events insert notifications in the same transaction as the social write. Self-notify and either-direction blocks are skipped. SignalR `unreadCount` pushes run after commit and are best-effort. Lists and unread counts recheck actor suspension/blocks and post/comment visibility (`VisiblePosts` with archived-for-owner, `VisibleComments`). Mentions and message notifications remain later work.

## API and SignalR

`GET /api/notifications`, `PUT /api/notifications/{id}/read`, `POST /api/notifications/read-all` and `GET /api/notifications/unread-count` require an active recipient JWT. OpenAPI has 47 paths. Data Protection cursors bind viewer and limit. Hub `/hubs/notifications` uses JWT (header or `access_token` query for websockets), server group `user:{id}`, and events `notification` / `unreadCount`. SQL remains the source of truth for reconnect catch-up.

## Frontend

`/notifications` lists events with mark-one and mark-all-read, refresh and infinite scroll. The nav shows an unread badge from `/api/notifications/unread-count`. Static branding is preserved.

## Verification

Verification on 23 November passed 189 unit, 312 SQL/API integration, 71 frontend and 11 Playwright tests (full browser suite about 5.7 minutes). Builds, TypeScript, ESLint, production build and EF model drift passed. Phase 14 is signed off; stop before Phase 15 Messaging.
