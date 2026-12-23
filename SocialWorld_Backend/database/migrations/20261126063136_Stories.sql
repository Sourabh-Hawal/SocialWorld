BEGIN TRANSACTION;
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

CREATE TABLE [StoryViews] (
    [StoryId] uniqueidentifier NOT NULL,
    [ViewerId] uniqueidentifier NOT NULL,
    [ViewedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_StoryViews_ViewedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_StoryViews] PRIMARY KEY ([StoryId], [ViewerId]),
    CONSTRAINT [FK_StoryViews_AspNetUsers_ViewerId] FOREIGN KEY ([ViewerId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_StoryViews_Stories_StoryId] FOREIGN KEY ([StoryId]) REFERENCES [Stories] ([Id])
);

CREATE INDEX [IX_Stories_ExpiresAtUtc_CreatedAtUtc_Id] ON [Stories] ([ExpiresAtUtc], [CreatedAtUtc] DESC, [Id] DESC) WHERE [DeletedAtUtc] IS NULL;

CREATE INDEX [IX_Stories_UserId_CreatedAtUtc_Id] ON [Stories] ([UserId], [CreatedAtUtc] DESC, [Id] DESC);

CREATE INDEX [IX_StoryMedia_AssetId] ON [StoryMedia] ([AssetId]);

CREATE UNIQUE INDEX [UQ_StoryMedia_StoryId_AssetId] ON [StoryMedia] ([StoryId], [AssetId]);

CREATE UNIQUE INDEX [UQ_StoryMedia_StoryId_Position] ON [StoryMedia] ([StoryId], [Position]);

CREATE INDEX [IX_StoryViews_ViewerId_ViewedAtUtc_StoryId] ON [StoryViews] ([ViewerId], [ViewedAtUtc] DESC, [StoryId] DESC);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261126063136_Stories', N'10.0.13');

COMMIT;
GO

