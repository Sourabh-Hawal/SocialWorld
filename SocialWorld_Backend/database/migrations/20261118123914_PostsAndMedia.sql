BEGIN TRANSACTION;
CREATE TABLE [Hashtags] (
    [Id] uniqueidentifier NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    [NormalizedName] nvarchar(100) NOT NULL,
    [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_Hashtags_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Hashtags] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Hashtags_Name] CHECK (LEN([Name]) > 0),
    CONSTRAINT [CK_Hashtags_NormalizedName] CHECK (LEN([NormalizedName]) > 0)
);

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

CREATE TABLE [PostHashtags] (
    [PostId] uniqueidentifier NOT NULL,
    [HashtagId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_PostHashtags] PRIMARY KEY ([PostId], [HashtagId]),
    CONSTRAINT [FK_PostHashtags_Hashtags_HashtagId] FOREIGN KEY ([HashtagId]) REFERENCES [Hashtags] ([Id]),
    CONSTRAINT [FK_PostHashtags_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id])
);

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

CREATE TABLE [PostUserTags] (
    [PostId] uniqueidentifier NOT NULL,
    [TaggedUserId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_PostUserTags_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_PostUserTags] PRIMARY KEY ([PostId], [TaggedUserId]),
    CONSTRAINT [FK_PostUserTags_AspNetUsers_TaggedUserId] FOREIGN KEY ([TaggedUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_PostUserTags_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id])
);

CREATE UNIQUE INDEX [UQ_Hashtags_NormalizedName] ON [Hashtags] ([NormalizedName]);

CREATE INDEX [IX_PostHashtags_HashtagId_PostId] ON [PostHashtags] ([HashtagId], [PostId]);

CREATE INDEX [IX_PostMedia_AssetId] ON [PostMedia] ([AssetId]);

CREATE UNIQUE INDEX [UQ_PostMedia_PostId_AssetId] ON [PostMedia] ([PostId], [AssetId]);

CREATE UNIQUE INDEX [UQ_PostMedia_PostId_Position] ON [PostMedia] ([PostId], [Position]);

CREATE INDEX [IX_Posts_UserId_CreatedAtUtc] ON [Posts] ([UserId], [CreatedAtUtc] DESC, [Id] DESC);

CREATE INDEX [IX_PostUserTags_TaggedUserId] ON [PostUserTags] ([TaggedUserId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261118123914_PostsAndMedia', N'10.0.13');

COMMIT;
GO

