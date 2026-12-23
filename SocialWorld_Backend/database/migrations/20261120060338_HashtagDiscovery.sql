BEGIN TRANSACTION;
ALTER TABLE [Hashtags] DROP CONSTRAINT [CK_Hashtags_NormalizedName];

DROP INDEX [UQ_Hashtags_NormalizedName] ON [Hashtags];
DECLARE @var nvarchar(max);
SELECT @var = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Hashtags]') AND [c].[name] = N'NormalizedName');
IF @var IS NOT NULL EXEC(N'ALTER TABLE [Hashtags] DROP CONSTRAINT ' + @var + ';');
ALTER TABLE [Hashtags] ALTER COLUMN [NormalizedName] nvarchar(100) COLLATE Latin1_General_100_BIN2 NOT NULL;
CREATE UNIQUE INDEX [UQ_Hashtags_NormalizedName] ON [Hashtags] ([NormalizedName]);

ALTER TABLE [Hashtags] ADD CONSTRAINT [CK_Hashtags_NormalizedName] CHECK (LEN([NormalizedName]) > 0);

CREATE INDEX [IX_Posts_Discovery_CreatedAtUtc_Id] ON [Posts] ([CreatedAtUtc] DESC, [Id] DESC) WHERE [DeletedAtUtc] IS NULL AND [ArchivedAtUtc] IS NULL;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261120060338_HashtagDiscovery', N'10.0.13');

COMMIT;
GO

