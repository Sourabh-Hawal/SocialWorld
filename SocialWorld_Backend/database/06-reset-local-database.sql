-- DESTRUCTIVE: LOCAL DEVELOPMENT ONLY. NEVER part of setup, tests, or migrations.
-- Requires separate explicit authorization to destroy SocialWorldDb and all data.
-- Connect ONLY to (localdb)\MSSQLLocalDB with master selected.
-- After reviewing a backup, manually replace NOT_CONFIRMED below.
SET NOCOUNT ON;
DECLARE @Confirmation nvarchar(100) = N'NOT_CONFIRMED';
IF @Confirmation <> N'DELETE LOCAL SocialWorldDb AND ALL DATA'
    THROW 51006, 'Reset refused: explicit destructive confirmation is missing.', 1;
IF CONVERT(int, SERVERPROPERTY('IsLocalDB')) <> 1 OR DB_NAME() <> N'master'
    THROW 51007, 'Reset refused: requires LocalDB with master selected.', 1;
IF DB_ID(N'SocialWorldDb') IS NULL
    THROW 51008, 'Reset refused: SocialWorldDb does not exist.', 1;
-- Names are literals; no dynamic caller-provided server/database substitution.
ALTER DATABASE [SocialWorldDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
DROP DATABASE [SocialWorldDb];
-- Recreate manually using one documented installation path only.
