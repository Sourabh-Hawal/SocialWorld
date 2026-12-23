BEGIN TRANSACTION;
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

CREATE TABLE [PostLikes] (
    [PostId] uniqueidentifier NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_PostLikes_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_PostLikes] PRIMARY KEY ([PostId], [UserId]),
    CONSTRAINT [FK_PostLikes_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_PostLikes_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id])
);

CREATE TABLE [SavedPosts] (
    [UserId] uniqueidentifier NOT NULL,
    [PostId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_SavedPosts_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_SavedPosts] PRIMARY KEY ([UserId], [PostId]),
    CONSTRAINT [FK_SavedPosts_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_SavedPosts_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id])
);

CREATE TABLE [CommentLikes] (
    [CommentId] uniqueidentifier NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_CommentLikes_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_CommentLikes] PRIMARY KEY ([CommentId], [UserId]),
    CONSTRAINT [FK_CommentLikes_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_CommentLikes_Comments_CommentId] FOREIGN KEY ([CommentId]) REFERENCES [Comments] ([Id])
);

CREATE INDEX [IX_CommentLikes_UserId] ON [CommentLikes] ([UserId]);

CREATE INDEX [IX_Comments_ParentCommentId_PostId] ON [Comments] ([ParentCommentId], [PostId]);

CREATE INDEX [IX_Comments_PostId_CreatedAtUtc_Id] ON [Comments] ([PostId], [CreatedAtUtc], [Id]);

CREATE INDEX [IX_Comments_UserId] ON [Comments] ([UserId]);

CREATE INDEX [IX_PostLikes_PostId_CreatedAtUtc_UserId] ON [PostLikes] ([PostId], [CreatedAtUtc] DESC, [UserId] DESC);

CREATE INDEX [IX_PostLikes_UserId] ON [PostLikes] ([UserId]);

CREATE INDEX [IX_SavedPosts_PostId] ON [SavedPosts] ([PostId]);

CREATE INDEX [IX_SavedPosts_UserId_CreatedAtUtc_PostId] ON [SavedPosts] ([UserId], [CreatedAtUtc] DESC, [PostId] DESC);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261119055207_LikesCommentsAndSaves', N'10.0.13');

COMMIT;
GO

