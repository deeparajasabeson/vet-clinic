IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229231448_InitialCreate'
)
BEGIN
    CREATE TABLE [AppointmentRequests] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [Phone] nvarchar(30) NOT NULL,
        [Email] nvarchar(200) NOT NULL,
        [Message] nvarchar(1000) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_AppointmentRequests] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229231448_InitialCreate'
)
BEGIN
    CREATE TABLE [Services] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [Description] nvarchar(400) NOT NULL,
        [Price] decimal(10,2) NOT NULL,
        [IsStartingPrice] bit NOT NULL,
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_Services] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229231448_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Description', N'IsStartingPrice', N'Name', N'Price', N'SortOrder') AND [object_id] = OBJECT_ID(N'[Services]'))
        SET IDENTITY_INSERT [Services] ON;
    EXEC(N'INSERT INTO [Services] ([Id], [Description], [IsStartingPrice], [Name], [Price], [SortOrder])
    VALUES (1, N''Nose-to-tail checkup with a personalized care plan for every life stage.'', CAST(0 AS bit), N''Wellness Exam'', 65.0, 1),
    (2, N''Core and lifestyle vaccines for dogs and cats, tailored to their risk.'', CAST(1 AS bit), N''Vaccinations'', 28.0, 2),
    (3, N''Cleaning and polishing under anesthesia with a full oral assessment.'', CAST(1 AS bit), N''Dental Cleaning'', 285.0, 3),
    (4, N''Safe surgery with pre-anesthetic screening and attentive recovery care.'', CAST(1 AS bit), N''Spay & Neuter'', 250.0, 4),
    (5, N''In-house bloodwork, urinalysis and digital X-ray for quicker answers.'', CAST(1 AS bit), N''Diagnostics & Lab'', 95.0, 5),
    (6, N''A permanent ID that helps bring your companion home.'', CAST(0 AS bit), N''Microchipping'', 55.0, 6)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Description', N'IsStartingPrice', N'Name', N'Price', N'SortOrder') AND [object_id] = OBJECT_ID(N'[Services]'))
        SET IDENTITY_INSERT [Services] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229231448_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261229231448_InitialCreate', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229232646_AddNotificationsAndAdmin'
)
BEGIN
    ALTER TABLE [AppointmentRequests] ADD [EmailAttempts] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229232646_AddNotificationsAndAdmin'
)
BEGIN
    ALTER TABLE [AppointmentRequests] ADD [EmailStatus] nvarchar(20) NOT NULL DEFAULT N'NotConfigured';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229232646_AddNotificationsAndAdmin'
)
BEGIN
    ALTER TABLE [AppointmentRequests] ADD [LastAttemptUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229232646_AddNotificationsAndAdmin'
)
BEGIN
    ALTER TABLE [AppointmentRequests] ADD [SmsAttempts] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229232646_AddNotificationsAndAdmin'
)
BEGIN
    ALTER TABLE [AppointmentRequests] ADD [SmsStatus] nvarchar(20) NOT NULL DEFAULT N'NotConfigured';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229232646_AddNotificationsAndAdmin'
)
BEGIN
    ALTER TABLE [AppointmentRequests] ADD [Status] nvarchar(20) NOT NULL DEFAULT N'New';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229232646_AddNotificationsAndAdmin'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261229232646_AddNotificationsAndAdmin', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229235549_AddUsersAndJwt'
)
BEGIN
    CREATE TABLE [Users] (
        [Id] int NOT NULL IDENTITY,
        [Username] nvarchar(50) NOT NULL,
        [PasswordHash] nvarchar(max) NOT NULL,
        [Role] nvarchar(20) NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229235549_AddUsersAndJwt'
)
BEGIN
    CREATE TABLE [RefreshTokens] (
        [Id] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [TokenHash] nvarchar(64) NOT NULL,
        [ExpiresUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RefreshTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229235549_AddUsersAndJwt'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RefreshTokens_TokenHash] ON [RefreshTokens] ([TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229235549_AddUsersAndJwt'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_UserId] ON [RefreshTokens] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229235549_AddUsersAndJwt'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_Username] ON [Users] ([Username]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229235549_AddUsersAndJwt'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261229235549_AddUsersAndJwt', N'10.0.16');
END;

COMMIT;
GO

