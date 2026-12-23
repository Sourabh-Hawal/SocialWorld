-- Read-only baseline diagnostics; select SocialWorldDb before execution.
SET NOCOUNT ON;
SELECT MigrationId, ProductVersion FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;
SELECT Name, NormalizedName FROM dbo.AspNetRoles ORDER BY Name;
SELECT N'AspNetUsers' AS TableName, COUNT_BIG(*) AS [RowCount] FROM dbo.AspNetUsers
UNION ALL SELECT N'AspNetRoles', COUNT_BIG(*) FROM dbo.AspNetRoles
UNION ALL SELECT N'AspNetUserRoles', COUNT_BIG(*) FROM dbo.AspNetUserRoles
UNION ALL SELECT N'AspNetUserClaims', COUNT_BIG(*) FROM dbo.AspNetUserClaims
UNION ALL SELECT N'AspNetRoleClaims', COUNT_BIG(*) FROM dbo.AspNetRoleClaims
UNION ALL SELECT N'AspNetUserLogins', COUNT_BIG(*) FROM dbo.AspNetUserLogins
UNION ALL SELECT N'AspNetUserTokens', COUNT_BIG(*) FROM dbo.AspNetUserTokens
UNION ALL SELECT N'AuthSessions', COUNT_BIG(*) FROM dbo.AuthSessions
UNION ALL SELECT N'RefreshTokens', COUNT_BIG(*) FROM dbo.RefreshTokens
UNION ALL SELECT N'UserProfiles', COUNT_BIG(*) FROM dbo.UserProfiles
UNION ALL SELECT N'MediaAssets', COUNT_BIG(*) FROM dbo.MediaAssets
UNION ALL SELECT N'UserFollows', COUNT_BIG(*) FROM dbo.UserFollows
UNION ALL SELECT N'FollowRequests', COUNT_BIG(*) FROM dbo.FollowRequests
UNION ALL SELECT N'UserSettings', COUNT_BIG(*) FROM dbo.UserSettings
UNION ALL SELECT N'UserBlocks', COUNT_BIG(*) FROM dbo.UserBlocks
UNION ALL SELECT N'Posts', COUNT_BIG(*) FROM dbo.Posts
UNION ALL SELECT N'PostMedia', COUNT_BIG(*) FROM dbo.PostMedia
UNION ALL SELECT N'Hashtags', COUNT_BIG(*) FROM dbo.Hashtags
UNION ALL SELECT N'PostHashtags', COUNT_BIG(*) FROM dbo.PostHashtags
UNION ALL SELECT N'PostUserTags', COUNT_BIG(*) FROM dbo.PostUserTags
UNION ALL SELECT N'PostLikes', COUNT_BIG(*) FROM dbo.PostLikes
UNION ALL SELECT N'Comments', COUNT_BIG(*) FROM dbo.Comments
UNION ALL SELECT N'CommentLikes', COUNT_BIG(*) FROM dbo.CommentLikes
UNION ALL SELECT N'SavedPosts', COUNT_BIG(*) FROM dbo.SavedPosts;
SELECT r.Name, COUNT_BIG(ur.UserId) AS MemberCount
FROM dbo.AspNetRoles r LEFT JOIN dbo.AspNetUserRoles ur ON ur.RoleId = r.Id
GROUP BY r.Name ORDER BY r.Name;
-- Notification and messaging diagnostics remain with their owning phases.
-- Do not print hashes, stamps, tokens, passwords or personal account data.
