BEGIN TRANSACTION;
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

CREATE INDEX [IX_MediaAssets_OwnerUserId] ON [MediaAssets] ([OwnerUserId]);

CREATE UNIQUE INDEX [UQ_MediaAssets_StorageKey] ON [MediaAssets] ([StorageKey]);

CREATE INDEX [IX_UserProfiles_AvatarAssetId_UserId] ON [UserProfiles] ([AvatarAssetId], [UserId]);

CREATE UNIQUE INDEX [UQ_UserProfiles_AvatarAssetId] ON [UserProfiles] ([AvatarAssetId]) WHERE [AvatarAssetId] IS NOT NULL;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261112083248_UserProfilesAndMediaAssets', N'10.0.13');

COMMIT;
GO

