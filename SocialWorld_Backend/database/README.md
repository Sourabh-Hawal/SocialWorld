# SocialWorld database scripts

Schema definition through Phase 18, 2 December 2026. Thirteen EF migrations end with `20261201114143_ReportingModeration`. There are 36 application tables and 61 NO ACTION foreign keys, plus `__EFMigrationsHistory`; product version is 10.0.13. Phase 18 adds typed confidential reports, moderator actions and audit logs. Installation results for the selected SocialWorldDb are recorded in the [execution report](../docs/26-TEST-EXECUTION-REPORT.md). Preserve existing data; no reset is required.

## Install paths

Path A: `dotnet ef database update --project src/SocialWorld.Infrastructure --startup-project src/SocialWorld.Infrastructure`

Path B: apply generated idempotent `02-full-schema.sql` including history inserts.

## Artifacts

- `02-full-schema.sql`: generated idempotent installation SQL through Reporting and Moderation.
- `03-seed-roles.sql`: role seed.
- Versioned review SQL under `migrations/`, ending with `migrations/20261201114143_ReportingModeration.sql`.
- `migrations/20261016123309_InitialAccounts.sql`: generated versioned review SQL for the Identity baseline.
- `migrations/20261030060025_AuthSessionsAndRefreshTokens.sql`: generated versioned review SQL for the session/refresh schema.
- `migrations/20261112083248_UserProfilesAndMediaAssets.sql`: generated versioned review SQL for profiles and media assets.
- `migrations/20261112091108_FollowSystem.sql`: generated versioned review SQL for follows, follow requests, and the minimal private-account settings row.
- `migrations/20261117074345_PrivacyAndBlocking.sql`: generated versioned review SQL for Theme and UserBlocks.
- `migrations/20261118123914_PostsAndMedia.sql`: generated Phase 9 posts/media review SQL.
- `migrations/20261119055207_LikesCommentsAndSaves.sql`: generated Phase 11 interaction review SQL.
- `migrations/20261120060338_HashtagDiscovery.sql`: generated Phase 12 review SQL for binary hashtag identity and the filtered descending post discovery index.
- `migrations/20261123080950_Notifications.sql`: generated Phase 14 review SQL for recipient notifications (no MessageId).
- `migrations/20261123115144_DirectMessaging.sql`: generated Phase 15 review SQL for messaging tables and the notification MessageId FK.
- `migrations/20261126063136_Stories.sql`: generated Phase 16 review SQL for Stories, StoryMedia and StoryViews.
- `migrations/20261127042412_Reels.sql`: generated Phase 17 review SQL for ReelViews and the Post Kind constraint.
- `migrations/20261201114143_ReportingModeration.sql`: generated Phase 18 review SQL for Reports, ModerationActions and AuditLogs, including target-integrity checks and NO ACTION foreign keys.

## Notes

The schema contains seven Identity tables and twenty-nine account/social tables, defined by thirteen migrations with 61 NO ACTION foreign keys. Notifications Kind is constrained to 1-8 and MessageId references Messages with NO ACTION. StoryViews and ReelViews use distinct composite keys; Stories enforce expiry/deletion checks and reels use the protected PostMedia path. Reports enforce one target matching `TargetType`, bounded reason/description values and a pending/closed timestamp invariant. ModerationActions record dismiss/remove decisions, while AuditLogs retain restricted actor/event/target/trace evidence. Identity schema V1, GUID keys and 128-character login/token key components remain unchanged.

```bash
dotnet ef migrations has-pending-model-changes --project src/SocialWorld.Infrastructure --startup-project src/SocialWorld.Infrastructure
```
