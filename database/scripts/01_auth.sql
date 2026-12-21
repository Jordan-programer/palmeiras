IF OBJECT_ID(N'[auth].[__EFMigrationsHistory_Auth]') IS NULL
BEGIN
    IF SCHEMA_ID(N'auth') IS NULL EXEC(N'CREATE SCHEMA [auth];');
    CREATE TABLE [auth].[__EFMigrationsHistory_Auth] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory_Auth] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [auth].[__EFMigrationsHistory_Auth]
    WHERE [MigrationId] = N'20261220030132_InitialAuth'
)
BEGIN
    IF SCHEMA_ID(N'rh') IS NULL EXEC(N'CREATE SCHEMA [rh];');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [auth].[__EFMigrationsHistory_Auth]
    WHERE [MigrationId] = N'20261220030132_InitialAuth'
)
BEGIN
    IF SCHEMA_ID(N'auth') IS NULL EXEC(N'CREATE SCHEMA [auth];');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [auth].[__EFMigrationsHistory_Auth]
    WHERE [MigrationId] = N'20261220030132_InitialAuth'
)
BEGIN
    CREATE TABLE [rh].[funcionario] (
        [id_funcionario] int NOT NULL IDENTITY,
        [nome] nvarchar(150) COLLATE Latin1_General_100_CI_AI NOT NULL,
        [email] nvarchar(200) COLLATE Latin1_General_100_CI_AI NOT NULL,
        [estado] nvarchar(20) NOT NULL,
        CONSTRAINT [PK_funcionario] PRIMARY KEY ([id_funcionario])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [auth].[__EFMigrationsHistory_Auth]
    WHERE [MigrationId] = N'20261220030132_InitialAuth'
)
BEGIN
    CREATE TABLE [auth].[perfil] (
        [id_perfil] int NOT NULL IDENTITY,
        [nome] nvarchar(50) NOT NULL,
        [modulo_acesso] nvarchar(50) NOT NULL,
        CONSTRAINT [PK_perfil] PRIMARY KEY ([id_perfil])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [auth].[__EFMigrationsHistory_Auth]
    WHERE [MigrationId] = N'20261220030132_InitialAuth'
)
BEGIN
    CREATE TABLE [auth].[utilizador] (
        [id_utilizador] int NOT NULL IDENTITY,
        [id_funcionario] int NULL,
        [username] nvarchar(60) COLLATE Latin1_General_100_CI_AI NOT NULL,
        [password_hash] nvarchar(255) NOT NULL,
        [id_perfil] int NOT NULL,
        [activo] bit NOT NULL,
        [ultimo_login] datetime2(0) NULL,
        CONSTRAINT [PK_utilizador] PRIMARY KEY ([id_utilizador]),
        CONSTRAINT [FK_utilizador_funcionario_id_funcionario] FOREIGN KEY ([id_funcionario]) REFERENCES [rh].[funcionario] ([id_funcionario]),
        CONSTRAINT [FK_utilizador_perfil_id_perfil] FOREIGN KEY ([id_perfil]) REFERENCES [auth].[perfil] ([id_perfil])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [auth].[__EFMigrationsHistory_Auth]
    WHERE [MigrationId] = N'20261220030132_InitialAuth'
)
BEGIN
    CREATE UNIQUE INDEX [IX_funcionario_email] ON [rh].[funcionario] ([email]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [auth].[__EFMigrationsHistory_Auth]
    WHERE [MigrationId] = N'20261220030132_InitialAuth'
)
BEGIN
    CREATE UNIQUE INDEX [IX_perfil_nome] ON [auth].[perfil] ([nome]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [auth].[__EFMigrationsHistory_Auth]
    WHERE [MigrationId] = N'20261220030132_InitialAuth'
)
BEGIN
    CREATE INDEX [IX_utilizador_id_funcionario] ON [auth].[utilizador] ([id_funcionario]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [auth].[__EFMigrationsHistory_Auth]
    WHERE [MigrationId] = N'20261220030132_InitialAuth'
)
BEGIN
    CREATE INDEX [IX_utilizador_id_perfil] ON [auth].[utilizador] ([id_perfil]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [auth].[__EFMigrationsHistory_Auth]
    WHERE [MigrationId] = N'20261220030132_InitialAuth'
)
BEGIN
    CREATE UNIQUE INDEX [IX_utilizador_username] ON [auth].[utilizador] ([username]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [auth].[__EFMigrationsHistory_Auth]
    WHERE [MigrationId] = N'20261220030132_InitialAuth'
)
BEGIN
    INSERT INTO [auth].[__EFMigrationsHistory_Auth] ([MigrationId], [ProductVersion])
    VALUES (N'20261220030132_InitialAuth', N'8.0.11');
END;
GO

COMMIT;
GO

