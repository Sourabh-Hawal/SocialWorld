BEGIN TRANSACTION;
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

CREATE INDEX [IX_Notifications_ActorId] ON [Notifications] ([ActorId]);

CREATE INDEX [IX_Notifications_CommentId] ON [Notifications] ([CommentId]);

CREATE INDEX [IX_Notifications_PostId] ON [Notifications] ([PostId]);

CREATE INDEX [IX_Notifications_RecipientId_IsRead_CreatedAtUtc_Id] ON [Notifications] ([RecipientId], [IsRead], [CreatedAtUtc] DESC, [Id] DESC);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261123080950_Notifications', N'10.0.13');

COMMIT;
GO

