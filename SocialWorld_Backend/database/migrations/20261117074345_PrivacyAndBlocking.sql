BEGIN TRANSACTION;
ALTER TABLE [UserSettings] ADD [Theme] nvarchar(10) NOT NULL CONSTRAINT [DF_UserSettings_Theme] DEFAULT N'system';

CREATE TABLE [UserBlocks] (
    [BlockerId] uniqueidentifier NOT NULL,
    [BlockedId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_UserBlocks_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_UserBlocks] PRIMARY KEY ([BlockerId], [BlockedId]),
    CONSTRAINT [CK_UserBlocks_NotSelf] CHECK ([BlockerId] <> [BlockedId]),
    CONSTRAINT [FK_UserBlocks_AspNetUsers_BlockedId] FOREIGN KEY ([BlockedId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_UserBlocks_AspNetUsers_BlockerId] FOREIGN KEY ([BlockerId]) REFERENCES [AspNetUsers] ([Id])
);

ALTER TABLE [UserSettings] ADD CONSTRAINT [CK_UserSettings_Theme] CHECK ([Theme] IN (N'system', N'light', N'dark'));

CREATE INDEX [IX_UserBlocks_BlockedId_BlockerId] ON [UserBlocks] ([BlockedId], [BlockerId]);

CREATE INDEX [IX_UserBlocks_BlockerId_CreatedAtUtc] ON [UserBlocks] ([BlockerId], [CreatedAtUtc], [BlockedId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261117074345_PrivacyAndBlocking', N'10.0.13');

COMMIT;
GO

