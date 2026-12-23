BEGIN TRANSACTION;
CREATE TABLE [AuthSessions] (
    [Id] uniqueidentifier NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_AuthSessions_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [AbsoluteExpiresAtUtc] datetime2(7) NOT NULL,
    [RevokedAtUtc] datetime2(7) NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_AuthSessions] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_AuthSessions_ExpiryAfterCreation] CHECK ([AbsoluteExpiresAtUtc] > [CreatedAtUtc]),
    CONSTRAINT [CK_AuthSessions_RevokedAfterCreation] CHECK ([RevokedAtUtc] IS NULL OR [RevokedAtUtc] >= [CreatedAtUtc]),
    CONSTRAINT [FK_AuthSessions_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
);

CREATE TABLE [RefreshTokens] (
    [Id] uniqueidentifier NOT NULL,
    [SessionId] uniqueidentifier NOT NULL,
    [TokenHash] binary(32) NOT NULL,
    [FamilyId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2(7) NOT NULL CONSTRAINT [DF_RefreshTokens_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [ExpiresAtUtc] datetime2(7) NOT NULL,
    [UsedAtUtc] datetime2(7) NULL,
    [RevokedAtUtc] datetime2(7) NULL,
    [ReplacedById] uniqueidentifier NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_RefreshTokens_ExpiryAfterCreation] CHECK ([ExpiresAtUtc] > [CreatedAtUtc]),
    CONSTRAINT [CK_RefreshTokens_NotSelfReplacement] CHECK ([ReplacedById] IS NULL OR [ReplacedById] <> [Id]),
    CONSTRAINT [CK_RefreshTokens_RevokedAfterCreation] CHECK ([RevokedAtUtc] IS NULL OR [RevokedAtUtc] >= [CreatedAtUtc]),
    CONSTRAINT [CK_RefreshTokens_UsedAfterCreation] CHECK ([UsedAtUtc] IS NULL OR [UsedAtUtc] >= [CreatedAtUtc]),
    CONSTRAINT [FK_RefreshTokens_AuthSessions_SessionId] FOREIGN KEY ([SessionId]) REFERENCES [AuthSessions] ([Id]),
    CONSTRAINT [FK_RefreshTokens_RefreshTokens_ReplacedById] FOREIGN KEY ([ReplacedById]) REFERENCES [RefreshTokens] ([Id])
);

CREATE INDEX [IX_AuthSessions_AbsoluteExpiresAtUtc] ON [AuthSessions] ([AbsoluteExpiresAtUtc]);

CREATE INDEX [IX_AuthSessions_UserId_Active] ON [AuthSessions] ([UserId], [RevokedAtUtc], [AbsoluteExpiresAtUtc]);

CREATE INDEX [IX_RefreshTokens_FamilyId] ON [RefreshTokens] ([FamilyId]);

CREATE INDEX [IX_RefreshTokens_SessionId_CreatedAtUtc] ON [RefreshTokens] ([SessionId], [CreatedAtUtc]);

CREATE UNIQUE INDEX [UQ_RefreshTokens_ReplacedById] ON [RefreshTokens] ([ReplacedById]) WHERE [ReplacedById] IS NOT NULL;

CREATE UNIQUE INDEX [UQ_RefreshTokens_TokenHash] ON [RefreshTokens] ([TokenHash]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261030060025_AuthSessionsAndRefreshTokens', N'10.0.13');

COMMIT;
GO

