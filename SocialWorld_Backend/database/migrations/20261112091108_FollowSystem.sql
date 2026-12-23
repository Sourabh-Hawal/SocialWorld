BEGIN TRANSACTION;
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

CREATE TABLE [UserFollows] (
    [FollowerId] uniqueidentifier NOT NULL,
    [FollowedId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_UserFollows_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_UserFollows] PRIMARY KEY ([FollowerId], [FollowedId]),
    CONSTRAINT [CK_UserFollows_NotSelf] CHECK ([FollowerId] <> [FollowedId]),
    CONSTRAINT [FK_UserFollows_AspNetUsers_FollowedId] FOREIGN KEY ([FollowedId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_UserFollows_AspNetUsers_FollowerId] FOREIGN KEY ([FollowerId]) REFERENCES [AspNetUsers] ([Id])
);

CREATE TABLE [UserSettings] (
    [UserId] uniqueidentifier NOT NULL,
    [IsPrivate] bit NOT NULL CONSTRAINT [DF_UserSettings_IsPrivate] DEFAULT CAST(0 AS bit),
    [UpdatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_UserSettings_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_UserSettings] PRIMARY KEY ([UserId]),
    CONSTRAINT [FK_UserSettings_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
);

CREATE INDEX [IX_FollowRequests_TargetId_CreatedAtUtc] ON [FollowRequests] ([TargetId], [CreatedAtUtc], [Id]);

CREATE UNIQUE INDEX [UQ_FollowRequests_RequesterId_TargetId] ON [FollowRequests] ([RequesterId], [TargetId]);

CREATE INDEX [IX_UserFollows_FollowedId_CreatedAtUtc] ON [UserFollows] ([FollowedId], [CreatedAtUtc], [FollowerId]);

CREATE INDEX [IX_UserFollows_FollowerId_CreatedAtUtc] ON [UserFollows] ([FollowerId], [CreatedAtUtc], [FollowedId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261112091108_FollowSystem', N'10.0.13');

COMMIT;
GO

