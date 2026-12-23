BEGIN TRANSACTION;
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

CREATE INDEX [IX_AuditLogs_ActorId] ON [AuditLogs] ([ActorId]);

CREATE INDEX [IX_AuditLogs_CreatedAtUtc_Id] ON [AuditLogs] ([CreatedAtUtc] DESC, [Id] DESC);

CREATE INDEX [IX_ModerationActions_ModeratorId] ON [ModerationActions] ([ModeratorId]);

CREATE INDEX [IX_ModerationActions_ReportId_CreatedAtUtc] ON [ModerationActions] ([ReportId], [CreatedAtUtc] DESC, [Id] DESC);

CREATE INDEX [IX_Reports_ReporterId_CreatedAtUtc] ON [Reports] ([ReporterId], [CreatedAtUtc]);

CREATE INDEX [IX_Reports_Status_CreatedAtUtc_Id] ON [Reports] ([Status], [CreatedAtUtc] DESC, [Id] DESC);

CREATE INDEX [IX_Reports_TargetCommentId] ON [Reports] ([TargetCommentId]);

CREATE INDEX [IX_Reports_TargetPostId] ON [Reports] ([TargetPostId]);

CREATE INDEX [IX_Reports_TargetUserId] ON [Reports] ([TargetUserId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261201114143_ReportingModeration', N'10.0.13');

COMMIT;
GO

