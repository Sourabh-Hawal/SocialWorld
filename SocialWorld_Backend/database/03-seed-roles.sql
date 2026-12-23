-- Supplemental idempotent seed. InitialAccounts already seeds these same roles.
-- Run in the selected application/test catalog after its migration; no USE here.
-- Preserve existing stamps, extra roles, users and memberships. Never grant a role.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.AspNetRoles', N'U') IS NULL
    THROW 51003, 'Apply the EF-generated schema before seeding roles.', 1;
DECLARE @Roles TABLE (Id uniqueidentifier PRIMARY KEY, Name nvarchar(256), NormalizedName nvarchar(256), ConcurrencyStamp nvarchar(max));
INSERT INTO @Roles VALUES
('8b5bf53c-55fb-4a02-a3b9-c8d0a1daebd1', N'User', N'USER', N'socialworld-role-user-v1'),
('c4d7d2f2-6c82-48b6-bb4c-9a0c20f3f822', N'Moderator', N'MODERATOR', N'socialworld-role-moderator-v1'),
('eab95e8d-f1d4-4705-9d65-caf46ed949c4', N'Admin', N'ADMIN', N'socialworld-role-admin-v1');
BEGIN TRY
    BEGIN TRANSACTION;
    IF EXISTS (
        SELECT 1 FROM dbo.AspNetRoles AS r WITH (UPDLOCK, HOLDLOCK)
        JOIN @Roles AS s ON r.Id = s.Id OR r.NormalizedName = s.NormalizedName
        WHERE r.Id <> s.Id OR r.Name <> s.Name OR r.NormalizedName <> s.NormalizedName
    )
        THROW 51004, 'Role identity collision: review existing roles; no changes applied.', 1;
    INSERT INTO dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
        SELECT s.Id, s.Name, s.NormalizedName, s.ConcurrencyStamp FROM @Roles AS s
        WHERE NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles AS r WITH (UPDLOCK, HOLDLOCK) WHERE r.Id = s.Id);
    COMMIT;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK;
    THROW;
END CATCH;
