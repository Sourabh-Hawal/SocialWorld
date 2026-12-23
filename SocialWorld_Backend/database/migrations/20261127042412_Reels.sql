BEGIN TRANSACTION;
ALTER TABLE [Posts] DROP CONSTRAINT [CK_Posts_Kind];

CREATE TABLE [ReelViews] (
    [PostId] uniqueidentifier NOT NULL,
    [ViewerId] uniqueidentifier NOT NULL,
    [ViewedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_ReelViews_ViewedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ReelViews] PRIMARY KEY ([PostId], [ViewerId]),
    CONSTRAINT [FK_ReelViews_AspNetUsers_ViewerId] FOREIGN KEY ([ViewerId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_ReelViews_Posts_PostId] FOREIGN KEY ([PostId]) REFERENCES [Posts] ([Id])
);

ALTER TABLE [Posts] ADD CONSTRAINT [CK_Posts_Kind] CHECK ([Kind] IN (0, 1));

CREATE INDEX [IX_ReelViews_PostId_ViewedAtUtc] ON [ReelViews] ([PostId], [ViewedAtUtc], [ViewerId]);

CREATE INDEX [IX_ReelViews_ViewerId] ON [ReelViews] ([ViewerId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261127042412_Reels', N'10.0.13');

COMMIT;
GO

