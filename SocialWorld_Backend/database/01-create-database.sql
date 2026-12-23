-- Non-destructive LocalDB bootstrap. Connect to (localdb)\MSSQLLocalDB, master.
-- Never changes/replaces an existing SocialWorldDb.
SET NOCOUNT ON;
IF CONVERT(int, SERVERPROPERTY('IsLocalDB')) <> 1
    THROW 51001, 'This bootstrap is restricted to LocalDB.', 1;
IF DB_NAME() <> N'master'
    THROW 51002, 'Connect to master before running this bootstrap.', 1;
IF DB_ID(N'SocialWorldDb') IS NULL
    EXEC(N'CREATE DATABASE [SocialWorldDb]');
SELECT name, compatibility_level FROM sys.databases WHERE name = N'SocialWorldDb';
