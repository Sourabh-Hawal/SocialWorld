IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016123309_InitialAccounts'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(256) NOT NULL,
        [NormalizedName] nvarchar(256) NOT NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_AspNetRoles_Name] CHECK (LEN(LTRIM(RTRIM([Name]))) > 0),
        CONSTRAINT [CK_AspNetRoles_NormalizedName] CHECK (LEN(LTRIM(RTRIM([NormalizedName]))) > 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016123309_InitialAccounts'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] uniqueidentifier NOT NULL,
        [DisplayName] nvarchar(80) NOT NULL,
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_AspNetUsers_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [IsSuspended] bit NOT NULL CONSTRAINT [DF_AspNetUsers_IsSuspended] DEFAULT CAST(0 AS bit),
        [UserName] nvarchar(30) NOT NULL,
        [NormalizedUserName] nvarchar(30) NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [NormalizedEmail] nvarchar(256) NOT NULL,
        [EmailConfirmed] bit NOT NULL CONSTRAINT [DF_AspNetUsers_EmailConfirmed] DEFAULT CAST(0 AS bit),
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(256) NULL,
        [PhoneNumberConfirmed] bit NOT NULL CONSTRAINT [DF_AspNetUsers_PhoneNumberConfirmed] DEFAULT CAST(0 AS bit),
        [TwoFactorEnabled] bit NOT NULL CONSTRAINT [DF_AspNetUsers_TwoFactorEnabled] DEFAULT CAST(0 AS bit),
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL CONSTRAINT [DF_AspNetUsers_LockoutEnabled] DEFAULT CAST(1 AS bit),
        [AccessFailedCount] int NOT NULL CONSTRAINT [DF_AspNetUsers_AccessFailedCount] DEFAULT 0,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_AspNetUsers_AccessFailedCount] CHECK ([AccessFailedCount] >= 0),
        CONSTRAINT [CK_AspNetUsers_DisplayName] CHECK (LEN(LTRIM(RTRIM([DisplayName]))) > 0),
        CONSTRAINT [CK_AspNetUsers_Email] CHECK (LEN(LTRIM(RTRIM([Email]))) > 0),
        CONSTRAINT [CK_AspNetUsers_NormalizedEmail] CHECK (LEN(LTRIM(RTRIM([NormalizedEmail]))) > 0),
        CONSTRAINT [CK_AspNetUsers_NormalizedUserName] CHECK (LEN([NormalizedUserName]) BETWEEN 3 AND 30 AND [NormalizedUserName] COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[^A-Z0-9_]%'),
        CONSTRAINT [CK_AspNetUsers_UserName] CHECK (LEN([UserName]) BETWEEN 3 AND 30 AND [UserName] COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[^A-Za-z0-9_]%')
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016123309_InitialAccounts'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016123309_InitialAccounts'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016123309_InitialAccounts'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(128) NOT NULL,
        [ProviderKey] nvarchar(128) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016123309_InitialAccounts'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] uniqueidentifier NOT NULL,
        [RoleId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016123309_InitialAccounts'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] uniqueidentifier NOT NULL,
        [LoginProvider] nvarchar(128) NOT NULL,
        [Name] nvarchar(128) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016123309_InitialAccounts'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'ConcurrencyStamp', N'Name', N'NormalizedName') AND [object_id] = OBJECT_ID(N'[AspNetRoles]'))
        SET IDENTITY_INSERT [AspNetRoles] ON;
    EXEC(N'INSERT INTO [AspNetRoles] ([Id], [ConcurrencyStamp], [Name], [NormalizedName])
    VALUES (''8b5bf53c-55fb-4a02-a3b9-c8d0a1daebd1'', N''socialworld-role-user-v1'', N''User'', N''USER''),
    (''c4d7d2f2-6c82-48b6-bb4c-9a0c20f3f822'', N''socialworld-role-moderator-v1'', N''Moderator'', N''MODERATOR''),
    (''eab95e8d-f1d4-4705-9d65-caf46ed949c4'', N''socialworld-role-admin-v1'', N''Admin'', N''ADMIN'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'ConcurrencyStamp', N'Name', N'NormalizedName') AND [object_id] = OBJECT_ID(N'[AspNetRoles]'))
        SET IDENTITY_INSERT [AspNetRoles] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016123309_InitialAccounts'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016123309_InitialAccounts'
)
BEGIN
    CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016123309_InitialAccounts'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016123309_InitialAccounts'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016123309_InitialAccounts'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016123309_InitialAccounts'
)
BEGIN
    CREATE UNIQUE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016123309_InitialAccounts'
)
BEGIN
    CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261016123309_InitialAccounts'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261016123309_InitialAccounts', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030060025_AuthSessionsAndRefreshTokens'
)
BEGIN
    CREATE TABLE [AuthSessions] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_AuthSessions_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [AbsoluteExpiresAtUtc] datetime2(7) NOT NULL,
        [RevokedAtUtc] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_AuthSessions] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_AuthSessions_ExpiryAfterCreation] CHECK ([AbsoluteExpiresAtUtc] > [CreatedAtUtc]),
        CONSTRAINT [CK_AuthSessions_RevokedAfterCreation] CHECK ([RevokedAtUtc] IS NULL OR [RevokedAtUtc] >= [CreatedAtUtc]),
        CONSTRAINT [FK_AuthSessions_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030060025_AuthSessionsAndRefreshTokens'
)
BEGIN
    CREATE TABLE [RefreshTokens] (
        [Id] uniqueidentifier NOT NULL,
        [SessionId] uniqueidentifier NOT NULL,
        [TokenHash] binary(32) NOT NULL,
        [FamilyId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_RefreshTokens_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [ExpiresAtUtc] datetime2(7) NOT NULL,
        [UsedAtUtc] datetime2(7) NULL,
        [RevokedAtUtc] datetime2(7) NULL,
        [ReplacedById] uniqueidentifier NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_RefreshTokens_ExpiryAfterCreation] CHECK ([ExpiresAtUtc] > [CreatedAtUtc]),
        CONSTRAINT [CK_RefreshTokens_NotSelfReplacement] CHECK ([ReplacedById] IS NULL OR [ReplacedById] <> [Id]),
        CONSTRAINT [CK_RefreshTokens_RevokedAfterCreation] CHECK ([RevokedAtUtc] IS NULL OR [RevokedAtUtc] >= [CreatedAtUtc]),
        CONSTRAINT [CK_RefreshTokens_UsedAfterCreation] CHECK ([UsedAtUtc] IS NULL OR [UsedAtUtc] >= [CreatedAtUtc]),
        CONSTRAINT [FK_RefreshTokens_AuthSessions_SessionId] FOREIGN KEY ([SessionId]) REFERENCES [AuthSessions] ([Id]),
        CONSTRAINT [FK_RefreshTokens_RefreshTokens_ReplacedById] FOREIGN KEY ([ReplacedById]) REFERENCES [RefreshTokens] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030060025_AuthSessionsAndRefreshTokens'
)
BEGIN
    CREATE INDEX [IX_AuthSessions_AbsoluteExpiresAtUtc] ON [AuthSessions] ([AbsoluteExpiresAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030060025_AuthSessionsAndRefreshTokens'
)
BEGIN
    CREATE INDEX [IX_AuthSessions_UserId_Active] ON [AuthSessions] ([UserId], [RevokedAtUtc], [AbsoluteExpiresAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030060025_AuthSessionsAndRefreshTokens'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_FamilyId] ON [RefreshTokens] ([FamilyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030060025_AuthSessionsAndRefreshTokens'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_SessionId_CreatedAtUtc] ON [RefreshTokens] ([SessionId], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030060025_AuthSessionsAndRefreshTokens'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UQ_RefreshTokens_ReplacedById] ON [RefreshTokens] ([ReplacedById]) WHERE [ReplacedById] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030060025_AuthSessionsAndRefreshTokens'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_RefreshTokens_TokenHash] ON [RefreshTokens] ([TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261030060025_AuthSessionsAndRefreshTokens'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261030060025_AuthSessionsAndRefreshTokens', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112083248_UserProfilesAndMediaAssets'
)
BEGIN
    CREATE TABLE [MediaAssets] (
        [Id] uniqueidentifier NOT NULL,
        [OwnerUserId] uniqueidentifier NOT NULL,
        [StorageKey] nvarchar(260) NOT NULL,
        [ContentType] nvarchar(100) NOT NULL,
        [ByteLength] bigint NOT NULL,
        [Width] int NULL,
        [Height] int NULL,
        [DurationSeconds] decimal(8,2) NULL,
        [ProcessingStatus] tinyint NOT NULL CONSTRAINT [DF_MediaAssets_ProcessingStatus] DEFAULT CAST(0 AS tinyint),
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_MediaAssets_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_MediaAssets] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_MediaAssets_Id_OwnerUserId] UNIQUE ([Id], [OwnerUserId]),
        CONSTRAINT [CK_MediaAssets_ByteLength] CHECK ([ByteLength] > 0),
        CONSTRAINT [CK_MediaAssets_ContentType] CHECK (LEN([ContentType]) > 0),
        CONSTRAINT [CK_MediaAssets_Duration] CHECK ([DurationSeconds] IS NULL OR [DurationSeconds] >= 0),
        CONSTRAINT [CK_MediaAssets_Height] CHECK ([Height] IS NULL OR [Height] > 0),
        CONSTRAINT [CK_MediaAssets_Status] CHECK ([ProcessingStatus] IN (0, 1)),
        CONSTRAINT [CK_MediaAssets_StorageKey] CHECK (LEN([StorageKey]) > 0),
        CONSTRAINT [CK_MediaAssets_Width] CHECK ([Width] IS NULL OR [Width] > 0),
        CONSTRAINT [FK_MediaAssets_AspNetUsers_OwnerUserId] FOREIGN KEY ([OwnerUserId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112083248_UserProfilesAndMediaAssets'
)
BEGIN
    CREATE TABLE [UserProfiles] (
        [UserId] uniqueidentifier NOT NULL,
        [Bio] nvarchar(500) NULL,
        [Website] nvarchar(2048) NULL,
        [Location] nvarchar(100) NULL,
        [AvatarAssetId] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_UserProfiles_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_UserProfiles] PRIMARY KEY ([UserId]),
        CONSTRAINT [CK_UserProfiles_Bio] CHECK ([Bio] IS NULL OR LEN([Bio]) > 0),
        CONSTRAINT [CK_UserProfiles_Location] CHECK ([Location] IS NULL OR LEN([Location]) > 0),
        CONSTRAINT [CK_UserProfiles_Website] CHECK ([Website] IS NULL OR LEN([Website]) > 0),
        CONSTRAINT [FK_UserProfiles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_UserProfiles_MediaAssets_Avatar] FOREIGN KEY ([AvatarAssetId], [UserId]) REFERENCES [MediaAssets] ([Id], [OwnerUserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112083248_UserProfilesAndMediaAssets'
)
BEGIN
    CREATE INDEX [IX_MediaAssets_OwnerUserId] ON [MediaAssets] ([OwnerUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112083248_UserProfilesAndMediaAssets'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_MediaAssets_StorageKey] ON [MediaAssets] ([StorageKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112083248_UserProfilesAndMediaAssets'
)
BEGIN
    CREATE INDEX [IX_UserProfiles_AvatarAssetId_UserId] ON [UserProfiles] ([AvatarAssetId], [UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112083248_UserProfilesAndMediaAssets'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UQ_UserProfiles_AvatarAssetId] ON [UserProfiles] ([AvatarAssetId]) WHERE [AvatarAssetId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112083248_UserProfilesAndMediaAssets'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261112083248_UserProfilesAndMediaAssets', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112091108_FollowSystem'
)
BEGIN
    CREATE TABLE [FollowRequests] (
        [Id] uniqueidentifier NOT NULL,
        [RequesterId] uniqueidentifier NOT NULL,
        [TargetId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_FollowRequests_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_FollowRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_FollowRequests_NotSelf] CHECK ([RequesterId] <> [TargetId]),
        CONSTRAINT [FK_FollowRequests_AspNetUsers_RequesterId] FOREIGN KEY ([RequesterId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_FollowRequests_AspNetUsers_TargetId] FOREIGN KEY ([TargetId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112091108_FollowSystem'
)
BEGIN
    CREATE TABLE [UserFollows] (
        [FollowerId] uniqueidentifier NOT NULL,
        [FollowedId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_UserFollows_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_UserFollows] PRIMARY KEY ([FollowerId], [FollowedId]),
        CONSTRAINT [CK_UserFollows_NotSelf] CHECK ([FollowerId] <> [FollowedId]),
        CONSTRAINT [FK_UserFollows_AspNetUsers_FollowedId] FOREIGN KEY ([FollowedId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_UserFollows_AspNetUsers_FollowerId] FOREIGN KEY ([FollowerId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112091108_FollowSystem'
)
BEGIN
    CREATE TABLE [UserSettings] (
        [UserId] uniqueidentifier NOT NULL,
        [IsPrivate] bit NOT NULL CONSTRAINT [DF_UserSettings_IsPrivate] DEFAULT CAST(0 AS bit),
        [UpdatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_UserSettings_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_UserSettings] PRIMARY KEY ([UserId]),
        CONSTRAINT [FK_UserSettings_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112091108_FollowSystem'
)
BEGIN
    CREATE INDEX [IX_FollowRequests_TargetId_CreatedAtUtc] ON [FollowRequests] ([TargetId], [CreatedAtUtc], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112091108_FollowSystem'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_FollowRequests_RequesterId_TargetId] ON [FollowRequests] ([RequesterId], [TargetId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112091108_FollowSystem'
)
BEGIN
    CREATE INDEX [IX_UserFollows_FollowedId_CreatedAtUtc] ON [UserFollows] ([FollowedId], [CreatedAtUtc], [FollowerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112091108_FollowSystem'
)
BEGIN
    CREATE INDEX [IX_UserFollows_FollowerId_CreatedAtUtc] ON [UserFollows] ([FollowerId], [CreatedAtUtc], [FollowedId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112091108_FollowSystem'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261112091108_FollowSystem', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117074345_PrivacyAndBlocking'
)
BEGIN
    ALTER TABLE [UserSettings] ADD [Theme] nvarchar(10) NOT NULL CONSTRAINT [DF_UserSettings_Theme] DEFAULT N'system';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117074345_PrivacyAndBlocking'
)
BEGIN
    CREATE TABLE [UserBlocks] (
        [BlockerId] uniqueidentifier NOT NULL,
        [BlockedId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_UserBlocks_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_UserBlocks] PRIMARY KEY ([BlockerId], [BlockedId]),
        CONSTRAINT [CK_UserBlocks_NotSelf] CHECK ([BlockerId] <> [BlockedId]),
        CONSTRAINT [FK_UserBlocks_AspNetUsers_BlockedId] FOREIGN KEY ([BlockedId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_UserBlocks_AspNetUsers_BlockerId] FOREIGN KEY ([BlockerId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117074345_PrivacyAndBlocking'
)
BEGIN
    EXEC(N'ALTER TABLE [UserSettings] ADD CONSTRAINT [CK_UserSettings_Theme] CHECK ([Theme] IN (N''system'', N''light'', N''dark''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117074345_PrivacyAndBlocking'
)
BEGIN
    CREATE INDEX [IX_UserBlocks_BlockedId_BlockerId] ON [UserBlocks] ([BlockedId], [BlockerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117074345_PrivacyAndBlocking'
)
BEGIN
    CREATE INDEX [IX_UserBlocks_BlockerId_CreatedAtUtc] ON [UserBlocks] ([BlockerId], [CreatedAtUtc], [BlockedId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117074345_PrivacyAndBlocking'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261117074345_PrivacyAndBlocking', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118123914_PostsAndMedia'
)
BEGIN
    CREATE TABLE [Hashtags] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [NormalizedName] nvarchar(100) NOT NULL,
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_Hashtags_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_Hashtags] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Hashtags_Name] CHECK (LEN([Name]) > 0),
        CONSTRAINT [CK_Hashtags_NormalizedName] CHECK (LEN([NormalizedName]) > 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118123914_PostsAndMedia'
)
BEGIN
    CREATE TABLE [Posts] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Kind] tinyint NOT NULL CONSTRAINT [DF_Posts_Kind] DEFAULT CAST(0 AS tinyint),
        [Caption] nvarchar(2200) NULL,
        [Location] nvarchar(100) NULL,
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_Posts_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [UpdatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_Posts_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [ArchivedAtUtc] datetime2(7) NULL,
        [DeletedAtUtc] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Posts] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Posts_ArchiveDelete] CHECK ([DeletedAtUtc] IS NULL OR [ArchivedAtUtc] IS NULL OR [ArchivedAtUtc] <= [DeletedAtUtc]),
        CONSTRAINT [CK_Posts_Caption] CHECK ([Caption] IS NULL OR LEN([Caption]) > 0),
        CONSTRAINT [CK_Posts_Kind] CHECK ([Kind] = 0),
        CONSTRAINT [CK_Posts_Location] CHECK ([Location] IS NULL OR LEN([Location]) > 0),
        CONSTRAINT [FK_Posts_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118123914_PostsAndMedia'
)
BEGIN
    CREATE TABLE [PostHashtags] (
        [PostId] uniqueidentifier NOT NULL,
        [HashtagId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_PostHashtags] PRIMARY KEY ([PostId], [HashtagId]),
        CONSTRAINT [FK_PostHashtags_Hashtags_HashtagId] FOREIGN KEY ([HashtagId]) REFERENCES [Hashtags] ([Id]),
        CONSTRAINT [FK_PostHashtags_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118123914_PostsAndMedia'
)
BEGIN
    CREATE TABLE [PostMedia] (
        [Id] uniqueidentifier NOT NULL,
        [PostId] uniqueidentifier NOT NULL,
        [AssetId] uniqueidentifier NOT NULL,
        [Position] int NOT NULL,
        [AltText] nvarchar(500) NULL,
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_PostMedia_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_PostMedia] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_PostMedia_AltText] CHECK ([AltText] IS NULL OR LEN([AltText]) > 0),
        CONSTRAINT [CK_PostMedia_Position] CHECK ([Position] >= 0),
        CONSTRAINT [FK_PostMedia_MediaAssets_AssetId] FOREIGN KEY ([AssetId]) REFERENCES [MediaAssets] ([Id]),
        CONSTRAINT [FK_PostMedia_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118123914_PostsAndMedia'
)
BEGIN
    CREATE TABLE [PostUserTags] (
        [PostId] uniqueidentifier NOT NULL,
        [TaggedUserId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_PostUserTags_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_PostUserTags] PRIMARY KEY ([PostId], [TaggedUserId]),
        CONSTRAINT [FK_PostUserTags_AspNetUsers_TaggedUserId] FOREIGN KEY ([TaggedUserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_PostUserTags_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118123914_PostsAndMedia'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Hashtags_NormalizedName] ON [Hashtags] ([NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118123914_PostsAndMedia'
)
BEGIN
    CREATE INDEX [IX_PostHashtags_HashtagId_PostId] ON [PostHashtags] ([HashtagId], [PostId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118123914_PostsAndMedia'
)
BEGIN
    CREATE INDEX [IX_PostMedia_AssetId] ON [PostMedia] ([AssetId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118123914_PostsAndMedia'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_PostMedia_PostId_AssetId] ON [PostMedia] ([PostId], [AssetId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118123914_PostsAndMedia'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_PostMedia_PostId_Position] ON [PostMedia] ([PostId], [Position]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118123914_PostsAndMedia'
)
BEGIN
    CREATE INDEX [IX_Posts_UserId_CreatedAtUtc] ON [Posts] ([UserId], [CreatedAtUtc] DESC, [Id] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118123914_PostsAndMedia'
)
BEGIN
    CREATE INDEX [IX_PostUserTags_TaggedUserId] ON [PostUserTags] ([TaggedUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118123914_PostsAndMedia'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261118123914_PostsAndMedia', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119055207_LikesCommentsAndSaves'
)
BEGIN
    CREATE TABLE [Comments] (
        [Id] uniqueidentifier NOT NULL,
        [PostId] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [ParentCommentId] uniqueidentifier NULL,
        [Body] nvarchar(2000) NOT NULL,
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_Comments_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [UpdatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_Comments_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [DeletedAtUtc] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Comments] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_Comments_Id_PostId] UNIQUE ([Id], [PostId]),
        CONSTRAINT [CK_Comments_Body] CHECK ([DeletedAtUtc] IS NOT NULL OR LEN(LTRIM(RTRIM([Body]))) > 0),
        CONSTRAINT [CK_Comments_NotSelfParent] CHECK ([ParentCommentId] IS NULL OR [ParentCommentId] <> [Id]),
        CONSTRAINT [FK_Comments_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_Comments_Comments_ParentCommentId_PostId] FOREIGN KEY ([ParentCommentId], [PostId]) REFERENCES [Comments] ([Id], [PostId]),
        CONSTRAINT [FK_Comments_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119055207_LikesCommentsAndSaves'
)
BEGIN
    CREATE TABLE [PostLikes] (
        [PostId] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_PostLikes_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_PostLikes] PRIMARY KEY ([PostId], [UserId]),
        CONSTRAINT [FK_PostLikes_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_PostLikes_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119055207_LikesCommentsAndSaves'
)
BEGIN
    CREATE TABLE [SavedPosts] (
        [UserId] uniqueidentifier NOT NULL,
        [PostId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_SavedPosts_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_SavedPosts] PRIMARY KEY ([UserId], [PostId]),
        CONSTRAINT [FK_SavedPosts_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_SavedPosts_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119055207_LikesCommentsAndSaves'
)
BEGIN
    CREATE TABLE [CommentLikes] (
        [CommentId] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_CommentLikes_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_CommentLikes] PRIMARY KEY ([CommentId], [UserId]),
        CONSTRAINT [FK_CommentLikes_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_CommentLikes_Comments_CommentId] FOREIGN KEY ([CommentId]) REFERENCES [Comments] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119055207_LikesCommentsAndSaves'
)
BEGIN
    CREATE INDEX [IX_CommentLikes_UserId] ON [CommentLikes] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119055207_LikesCommentsAndSaves'
)
BEGIN
    CREATE INDEX [IX_Comments_ParentCommentId_PostId] ON [Comments] ([ParentCommentId], [PostId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119055207_LikesCommentsAndSaves'
)
BEGIN
    CREATE INDEX [IX_Comments_PostId_CreatedAtUtc_Id] ON [Comments] ([PostId], [CreatedAtUtc], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119055207_LikesCommentsAndSaves'
)
BEGIN
    CREATE INDEX [IX_Comments_UserId] ON [Comments] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119055207_LikesCommentsAndSaves'
)
BEGIN
    CREATE INDEX [IX_PostLikes_PostId_CreatedAtUtc_UserId] ON [PostLikes] ([PostId], [CreatedAtUtc] DESC, [UserId] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119055207_LikesCommentsAndSaves'
)
BEGIN
    CREATE INDEX [IX_PostLikes_UserId] ON [PostLikes] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119055207_LikesCommentsAndSaves'
)
BEGIN
    CREATE INDEX [IX_SavedPosts_PostId] ON [SavedPosts] ([PostId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119055207_LikesCommentsAndSaves'
)
BEGIN
    CREATE INDEX [IX_SavedPosts_UserId_CreatedAtUtc_PostId] ON [SavedPosts] ([UserId], [CreatedAtUtc] DESC, [PostId] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119055207_LikesCommentsAndSaves'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119055207_LikesCommentsAndSaves', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120060338_HashtagDiscovery'
)
BEGIN
    ALTER TABLE [Hashtags] DROP CONSTRAINT [CK_Hashtags_NormalizedName];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120060338_HashtagDiscovery'
)
BEGIN
    DROP INDEX [UQ_Hashtags_NormalizedName] ON [Hashtags];
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Hashtags]') AND [c].[name] = N'NormalizedName');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Hashtags] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Hashtags] ALTER COLUMN [NormalizedName] nvarchar(100) COLLATE Latin1_General_100_BIN2 NOT NULL;
    CREATE UNIQUE INDEX [UQ_Hashtags_NormalizedName] ON [Hashtags] ([NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120060338_HashtagDiscovery'
)
BEGIN
    EXEC(N'ALTER TABLE [Hashtags] ADD CONSTRAINT [CK_Hashtags_NormalizedName] CHECK (LEN([NormalizedName]) > 0)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120060338_HashtagDiscovery'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_Posts_Discovery_CreatedAtUtc_Id] ON [Posts] ([CreatedAtUtc] DESC, [Id] DESC) WHERE [DeletedAtUtc] IS NULL AND [ArchivedAtUtc] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120060338_HashtagDiscovery'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261120060338_HashtagDiscovery', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123080950_Notifications'
)
BEGIN
    CREATE TABLE [Notifications] (
        [Id] uniqueidentifier NOT NULL,
        [RecipientId] uniqueidentifier NOT NULL,
        [ActorId] uniqueidentifier NULL,
        [Kind] tinyint NOT NULL,
        [PostId] uniqueidentifier NULL,
        [CommentId] uniqueidentifier NULL,
        [IsRead] bit NOT NULL CONSTRAINT [DF_Notifications_IsRead] DEFAULT CAST(0 AS bit),
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_Notifications_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Notifications_Kind] CHECK ([Kind] BETWEEN 1 AND 7),
        CONSTRAINT [FK_Notifications_AspNetUsers_ActorId] FOREIGN KEY ([ActorId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_Notifications_AspNetUsers_RecipientId] FOREIGN KEY ([RecipientId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_Notifications_Comments_CommentId] FOREIGN KEY ([CommentId]) REFERENCES [Comments] ([Id]),
        CONSTRAINT [FK_Notifications_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123080950_Notifications'
)
BEGIN
    CREATE INDEX [IX_Notifications_ActorId] ON [Notifications] ([ActorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123080950_Notifications'
)
BEGIN
    CREATE INDEX [IX_Notifications_CommentId] ON [Notifications] ([CommentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123080950_Notifications'
)
BEGIN
    CREATE INDEX [IX_Notifications_PostId] ON [Notifications] ([PostId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123080950_Notifications'
)
BEGIN
    CREATE INDEX [IX_Notifications_RecipientId_IsRead_CreatedAtUtc_Id] ON [Notifications] ([RecipientId], [IsRead], [CreatedAtUtc] DESC, [Id] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123080950_Notifications'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261123080950_Notifications', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123115144_DirectMessaging'
)
BEGIN
    ALTER TABLE [Notifications] DROP CONSTRAINT [CK_Notifications_Kind];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123115144_DirectMessaging'
)
BEGIN
    ALTER TABLE [Notifications] ADD [MessageId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123115144_DirectMessaging'
)
BEGIN
    CREATE TABLE [Conversations] (
        [Id] uniqueidentifier NOT NULL,
        [Kind] tinyint NOT NULL CONSTRAINT [DF_Conversations_Kind] DEFAULT CAST(0 AS tinyint),
        [DirectPairKey] binary(32) NULL,
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_Conversations_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [UpdatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_Conversations_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_Conversations] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Conversations_Kind] CHECK ([Kind] = 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123115144_DirectMessaging'
)
BEGIN
    CREATE TABLE [ConversationMembers] (
        [ConversationId] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [JoinedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_ConversationMembers_JoinedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [LeftAtUtc] datetime2(7) NULL,
        CONSTRAINT [PK_ConversationMembers] PRIMARY KEY ([ConversationId], [UserId]),
        CONSTRAINT [FK_ConversationMembers_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_ConversationMembers_Conversations_ConversationId] FOREIGN KEY ([ConversationId]) REFERENCES [Conversations] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123115144_DirectMessaging'
)
BEGIN
    CREATE TABLE [Messages] (
        [Id] uniqueidentifier NOT NULL,
        [ConversationId] uniqueidentifier NOT NULL,
        [SenderId] uniqueidentifier NOT NULL,
        [ClientMessageId] uniqueidentifier NOT NULL,
        [Body] nvarchar(4000) NOT NULL,
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_Messages_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [DeletedAtUtc] datetime2(7) NULL,
        CONSTRAINT [PK_Messages] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Messages_Body] CHECK (LEN(LTRIM(RTRIM([Body]))) >= 1),
        CONSTRAINT [FK_Messages_AspNetUsers_SenderId] FOREIGN KEY ([SenderId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_Messages_ConversationMembers_ConversationId_SenderId] FOREIGN KEY ([ConversationId], [SenderId]) REFERENCES [ConversationMembers] ([ConversationId], [UserId]),
        CONSTRAINT [FK_Messages_Conversations_ConversationId] FOREIGN KEY ([ConversationId]) REFERENCES [Conversations] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123115144_DirectMessaging'
)
BEGIN
    CREATE TABLE [MessageReadReceipts] (
        [MessageId] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [ReadAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_MessageReadReceipts_ReadAtUtc] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_MessageReadReceipts] PRIMARY KEY ([MessageId], [UserId]),
        CONSTRAINT [FK_MessageReadReceipts_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_MessageReadReceipts_Messages_MessageId] FOREIGN KEY ([MessageId]) REFERENCES [Messages] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123115144_DirectMessaging'
)
BEGIN
    CREATE INDEX [IX_Notifications_MessageId] ON [Notifications] ([MessageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123115144_DirectMessaging'
)
BEGIN
    EXEC(N'ALTER TABLE [Notifications] ADD CONSTRAINT [CK_Notifications_Kind] CHECK ([Kind] BETWEEN 1 AND 8)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123115144_DirectMessaging'
)
BEGIN
    CREATE INDEX [IX_ConversationMembers_UserId_LeftAtUtc_ConversationId] ON [ConversationMembers] ([UserId], [LeftAtUtc], [ConversationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123115144_DirectMessaging'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UQ_Conversations_DirectPairKey] ON [Conversations] ([DirectPairKey]) WHERE [DirectPairKey] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123115144_DirectMessaging'
)
BEGIN
    CREATE INDEX [IX_MessageReadReceipts_UserId_ReadAtUtc_MessageId] ON [MessageReadReceipts] ([UserId], [ReadAtUtc], [MessageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123115144_DirectMessaging'
)
BEGIN
    CREATE INDEX [IX_Messages_ConversationId_CreatedAtUtc_Id] ON [Messages] ([ConversationId], [CreatedAtUtc] DESC, [Id] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123115144_DirectMessaging'
)
BEGIN
    CREATE INDEX [IX_Messages_SenderId] ON [Messages] ([SenderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123115144_DirectMessaging'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_Messages_SenderId_ClientMessageId] ON [Messages] ([ConversationId], [SenderId], [ClientMessageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123115144_DirectMessaging'
)
BEGIN
    ALTER TABLE [Notifications] ADD CONSTRAINT [FK_Notifications_Messages_MessageId] FOREIGN KEY ([MessageId]) REFERENCES [Messages] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123115144_DirectMessaging'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261123115144_DirectMessaging', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126063136_Stories'
)
BEGIN
    CREATE TABLE [Stories] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_Stories_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [ExpiresAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_Stories_ExpiresAtUtc] DEFAULT (SYSUTCDATETIME()),
        [DeletedAtUtc] datetime2(7) NULL,
        CONSTRAINT [PK_Stories] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Stories_DeleteExpiry] CHECK ([DeletedAtUtc] IS NULL OR [DeletedAtUtc] >= [CreatedAtUtc]),
        CONSTRAINT [CK_Stories_Expiry] CHECK ([ExpiresAtUtc] > [CreatedAtUtc]),
        CONSTRAINT [FK_Stories_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126063136_Stories'
)
BEGIN
    CREATE TABLE [StoryMedia] (
        [Id] uniqueidentifier NOT NULL,
        [StoryId] uniqueidentifier NOT NULL,
        [AssetId] uniqueidentifier NOT NULL,
        [Position] int NOT NULL,
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_StoryMedia_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_StoryMedia] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StoryMedia_Position] CHECK ([Position] >= 0),
        CONSTRAINT [FK_StoryMedia_MediaAssets_AssetId] FOREIGN KEY ([AssetId]) REFERENCES [MediaAssets] ([Id]),
        CONSTRAINT [FK_StoryMedia_Stories_StoryId] FOREIGN KEY ([StoryId]) REFERENCES [Stories] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126063136_Stories'
)
BEGIN
    CREATE TABLE [StoryViews] (
        [StoryId] uniqueidentifier NOT NULL,
        [ViewerId] uniqueidentifier NOT NULL,
        [ViewedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_StoryViews_ViewedAtUtc] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_StoryViews] PRIMARY KEY ([StoryId], [ViewerId]),
        CONSTRAINT [FK_StoryViews_AspNetUsers_ViewerId] FOREIGN KEY ([ViewerId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_StoryViews_Stories_StoryId] FOREIGN KEY ([StoryId]) REFERENCES [Stories] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126063136_Stories'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_Stories_ExpiresAtUtc_CreatedAtUtc_Id] ON [Stories] ([ExpiresAtUtc], [CreatedAtUtc] DESC, [Id] DESC) WHERE [DeletedAtUtc] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126063136_Stories'
)
BEGIN
    CREATE INDEX [IX_Stories_UserId_CreatedAtUtc_Id] ON [Stories] ([UserId], [CreatedAtUtc] DESC, [Id] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126063136_Stories'
)
BEGIN
    CREATE INDEX [IX_StoryMedia_AssetId] ON [StoryMedia] ([AssetId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126063136_Stories'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_StoryMedia_StoryId_AssetId] ON [StoryMedia] ([StoryId], [AssetId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126063136_Stories'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_StoryMedia_StoryId_Position] ON [StoryMedia] ([StoryId], [Position]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126063136_Stories'
)
BEGIN
    CREATE INDEX [IX_StoryViews_ViewerId_ViewedAtUtc_StoryId] ON [StoryViews] ([ViewerId], [ViewedAtUtc] DESC, [StoryId] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126063136_Stories'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261126063136_Stories', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127042412_Reels'
)
BEGIN
    ALTER TABLE [Posts] DROP CONSTRAINT [CK_Posts_Kind];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127042412_Reels'
)
BEGIN
    CREATE TABLE [ReelViews] (
        [PostId] uniqueidentifier NOT NULL,
        [ViewerId] uniqueidentifier NOT NULL,
        [ViewedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_ReelViews_ViewedAtUtc] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_ReelViews] PRIMARY KEY ([PostId], [ViewerId]),
        CONSTRAINT [FK_ReelViews_AspNetUsers_ViewerId] FOREIGN KEY ([ViewerId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_ReelViews_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127042412_Reels'
)
BEGIN
    EXEC(N'ALTER TABLE [Posts] ADD CONSTRAINT [CK_Posts_Kind] CHECK ([Kind] IN (0, 1))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127042412_Reels'
)
BEGIN
    CREATE INDEX [IX_ReelViews_PostId_ViewedAtUtc] ON [ReelViews] ([PostId], [ViewedAtUtc], [ViewerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127042412_Reels'
)
BEGIN
    CREATE INDEX [IX_ReelViews_ViewerId] ON [ReelViews] ([ViewerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127042412_Reels'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261127042412_Reels', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201114143_ReportingModeration'
)
BEGIN
    CREATE TABLE [AuditLogs] (
        [Id] uniqueidentifier NOT NULL,
        [ActorId] uniqueidentifier NULL,
        [EventType] nvarchar(80) NOT NULL,
        [TargetId] uniqueidentifier NULL,
        [TraceId] nvarchar(64) NULL,
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_AuditLogs_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AuditLogs_AspNetUsers_ActorId] FOREIGN KEY ([ActorId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201114143_ReportingModeration'
)
BEGIN
    CREATE TABLE [Reports] (
        [Id] uniqueidentifier NOT NULL,
        [ReporterId] uniqueidentifier NOT NULL,
        [TargetType] tinyint NOT NULL,
        [TargetUserId] uniqueidentifier NULL,
        [TargetPostId] uniqueidentifier NULL,
        [TargetCommentId] uniqueidentifier NULL,
        [Reason] nvarchar(50) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [Status] tinyint NOT NULL,
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_Reports_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        [ResolvedAtUtc] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Reports] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Reports_Reason] CHECK (LEN(LTRIM(RTRIM([Reason]))) > 0),
        CONSTRAINT [CK_Reports_ResolvedAt] CHECK ([Status] = 0 AND [ResolvedAtUtc] IS NULL OR [Status] IN (1,2) AND [ResolvedAtUtc] IS NOT NULL),
        CONSTRAINT [CK_Reports_Status] CHECK ([Status] IN (0,1,2)),
        CONSTRAINT [CK_Reports_TargetMatch] CHECK (([TargetType] = 1 AND [TargetUserId] IS NOT NULL AND [TargetPostId] IS NULL AND [TargetCommentId] IS NULL) OR ([TargetType] = 2 AND [TargetUserId] IS NULL AND [TargetPostId] IS NOT NULL AND [TargetCommentId] IS NULL) OR ([TargetType] = 3 AND [TargetUserId] IS NULL AND [TargetPostId] IS NULL AND [TargetCommentId] IS NOT NULL)),
        CONSTRAINT [CK_Reports_TargetType] CHECK ([TargetType] IN (1,2,3)),
        CONSTRAINT [FK_Reports_AspNetUsers_ReporterId] FOREIGN KEY ([ReporterId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_Reports_AspNetUsers_TargetUserId] FOREIGN KEY ([TargetUserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_Reports_Comments_TargetCommentId] FOREIGN KEY ([TargetCommentId]) REFERENCES [Comments] ([Id]),
        CONSTRAINT [FK_Reports_Posts_TargetPostId] FOREIGN KEY ([TargetPostId]) REFERENCES [Posts] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201114143_ReportingModeration'
)
BEGIN
    CREATE TABLE [ModerationActions] (
        [Id] uniqueidentifier NOT NULL,
        [ReportId] uniqueidentifier NOT NULL,
        [ModeratorId] uniqueidentifier NOT NULL,
        [ActionType] tinyint NOT NULL,
        [Note] nvarchar(1000) NULL,
        [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_ModerationActions_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_ModerationActions] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ModerationActions_ActionType] CHECK ([ActionType] IN (1,2)),
        CONSTRAINT [FK_ModerationActions_AspNetUsers_ModeratorId] FOREIGN KEY ([ModeratorId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_ModerationActions_Reports_ReportId] FOREIGN KEY ([ReportId]) REFERENCES [Reports] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201114143_ReportingModeration'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_ActorId] ON [AuditLogs] ([ActorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201114143_ReportingModeration'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_CreatedAtUtc_Id] ON [AuditLogs] ([CreatedAtUtc] DESC, [Id] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201114143_ReportingModeration'
)
BEGIN
    CREATE INDEX [IX_ModerationActions_ModeratorId] ON [ModerationActions] ([ModeratorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201114143_ReportingModeration'
)
BEGIN
    CREATE INDEX [IX_ModerationActions_ReportId_CreatedAtUtc] ON [ModerationActions] ([ReportId], [CreatedAtUtc] DESC, [Id] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201114143_ReportingModeration'
)
BEGIN
    CREATE INDEX [IX_Reports_ReporterId_CreatedAtUtc] ON [Reports] ([ReporterId], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201114143_ReportingModeration'
)
BEGIN
    CREATE INDEX [IX_Reports_Status_CreatedAtUtc_Id] ON [Reports] ([Status], [CreatedAtUtc] DESC, [Id] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201114143_ReportingModeration'
)
BEGIN
    CREATE INDEX [IX_Reports_TargetCommentId] ON [Reports] ([TargetCommentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201114143_ReportingModeration'
)
BEGIN
    CREATE INDEX [IX_Reports_TargetPostId] ON [Reports] ([TargetPostId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201114143_ReportingModeration'
)
BEGIN
    CREATE INDEX [IX_Reports_TargetUserId] ON [Reports] ([TargetUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201114143_ReportingModeration'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201114143_ReportingModeration', N'10.0.13');
END;

COMMIT;
GO

