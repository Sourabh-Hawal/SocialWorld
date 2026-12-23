BEGIN TRANSACTION;
ALTER TABLE [Notifications] DROP CONSTRAINT [CK_Notifications_Kind];

ALTER TABLE [Notifications] ADD [MessageId] uniqueidentifier NULL;

CREATE TABLE [Conversations] (
    [Id] uniqueidentifier NOT NULL,
    [Kind] tinyint NOT NULL CONSTRAINT [DF_Conversations_Kind] DEFAULT CAST(0 AS tinyint),
    [DirectPairKey] binary(32) NULL,
    [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_Conversations_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_Conversations_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Conversations] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Conversations_Kind] CHECK ([Kind] = 0)
);

CREATE TABLE [ConversationMembers] (
    [ConversationId] uniqueidentifier NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    [JoinedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_ConversationMembers_JoinedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [LeftAtUtc] datetime2(7) NULL,
    CONSTRAINT [PK_ConversationMembers] PRIMARY KEY ([ConversationId], [UserId]),
    CONSTRAINT [FK_ConversationMembers_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_ConversationMembers_Conversations_ConversationId] FOREIGN KEY ([ConversationId]) REFERENCES [Conversations] ([Id])
);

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

CREATE TABLE [MessageReadReceipts] (
    [MessageId] uniqueidentifier NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    [ReadAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_MessageReadReceipts_ReadAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_MessageReadReceipts] PRIMARY KEY ([MessageId], [UserId]),
    CONSTRAINT [FK_MessageReadReceipts_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_MessageReadReceipts_Messages_MessageId] FOREIGN KEY ([MessageId]) REFERENCES [Messages] ([Id])
);

CREATE INDEX [IX_Notifications_MessageId] ON [Notifications] ([MessageId]);

ALTER TABLE [Notifications] ADD CONSTRAINT [CK_Notifications_Kind] CHECK ([Kind] BETWEEN 1 AND 8);

CREATE INDEX [IX_ConversationMembers_UserId_LeftAtUtc_ConversationId] ON [ConversationMembers] ([UserId], [LeftAtUtc], [ConversationId]);

CREATE UNIQUE INDEX [UQ_Conversations_DirectPairKey] ON [Conversations] ([DirectPairKey]) WHERE [DirectPairKey] IS NOT NULL;

CREATE INDEX [IX_MessageReadReceipts_UserId_ReadAtUtc_MessageId] ON [MessageReadReceipts] ([UserId], [ReadAtUtc], [MessageId]);

CREATE INDEX [IX_Messages_ConversationId_CreatedAtUtc_Id] ON [Messages] ([ConversationId], [CreatedAtUtc] DESC, [Id] DESC);

CREATE INDEX [IX_Messages_SenderId] ON [Messages] ([SenderId]);

CREATE UNIQUE INDEX [UQ_Messages_SenderId_ClientMessageId] ON [Messages] ([ConversationId], [SenderId], [ClientMessageId]);

ALTER TABLE [Notifications] ADD CONSTRAINT [FK_Notifications_Messages_MessageId] FOREIGN KEY ([MessageId]) REFERENCES [Messages] ([Id]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261123115144_DirectMessaging', N'10.0.13');

COMMIT;
GO

