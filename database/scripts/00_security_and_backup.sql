-- =============================================================================
-- HotelGest (Palmeiras Suite Hotel) - Segurança e Backup/Restauro (SQL Server)
-- Executar como 'sa' ou sysadmin no SQL Server Management Studio / sqlcmd.
-- =============================================================================

USE master;
GO

IF DB_ID('HotelGest') IS NULL
BEGIN
    CREATE DATABASE [HotelGest];
END
GO

-- 1. Login e utilizador de aplicação com privilégios limitados (nunca usar 'sa' na API)
IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'hotelgest_app')
BEGIN
    -- Substituir a palavra-passe antes de executar em produção
    CREATE LOGIN [hotelgest_app] WITH PASSWORD = N'HotelGest#App2026!', CHECK_POLICY = ON;
END
GO

USE [HotelGest];
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'hotelgest_app')
BEGIN
    CREATE USER [hotelgest_app] FOR LOGIN [hotelgest_app];
END
GO

ALTER ROLE [db_datareader] ADD MEMBER [hotelgest_app];
ALTER ROLE [db_datawriter] ADD MEMBER [hotelgest_app];
GO

-- Permissões de execução por schema
IF SCHEMA_ID('auth') IS NOT NULL GRANT EXECUTE ON SCHEMA::[auth] TO [hotelgest_app];
IF SCHEMA_ID('reservas') IS NOT NULL GRANT EXECUTE ON SCHEMA::[reservas] TO [hotelgest_app];
IF SCHEMA_ID('publico') IS NOT NULL GRANT EXECUTE ON SCHEMA::[publico] TO [hotelgest_app];
IF SCHEMA_ID('rh') IS NOT NULL GRANT EXECUTE ON SCHEMA::[rh] TO [hotelgest_app];
GO

-- 2. Backup completo de exemplo (ajustar caminho conforme o SO / contentor)
-- BACKUP DATABASE [HotelGest]
-- TO DISK = N'/var/opt/mssql/backup/HotelGest_seed.bak'
-- WITH FORMAT, INIT, NAME = N'HotelGest-Full Database Backup';
-- GO

-- 3. Restauro de exemplo para o grupo carregar a mesma base
-- RESTORE DATABASE [HotelGest]
-- FROM DISK = N'/var/opt/mssql/backup/HotelGest_seed.bak'
-- WITH REPLACE;
-- GO
