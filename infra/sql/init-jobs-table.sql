-- =============================================================================
-- init-jobs-table.sql
--
-- Idempotent initialization script for the portaldb database and Jobs table.
-- Runs automatically on Aspire startup via WithCreationScript().
--
-- This script REPLACES the default Aspire database creation behaviour, so it
-- must handle both the CREATE DATABASE and the table/index setup.
--
-- Safe to run multiple times — every statement uses IF NOT EXISTS guards.
-- =============================================================================

-- 1. Create the database if it does not already exist
IF NOT EXISTS (SELECT 1 FROM sys.databases WHERE name = N'portaldb')
    CREATE DATABASE [portaldb];
GO

-- 2. Switch context to the target database
USE [portaldb];
GO

-- 3. Create the Jobs table if it does not already exist
IF NOT EXISTS (
    SELECT 1
    FROM sys.objects
    WHERE object_id = OBJECT_ID(N'[dbo].[Jobs]')
      AND type = N'U'
)
BEGIN
    CREATE TABLE [dbo].[Jobs]
    (
        [JobId]          uniqueidentifier  NOT NULL,
        [JobType]        nvarchar(20)      NOT NULL,
        [State]          nvarchar(20)      NOT NULL,
        [Parameters]     nvarchar(max)     NOT NULL,
        [CorrelationId]  uniqueidentifier  NOT NULL,
        [CreatedAt]      datetimeoffset    NOT NULL,
        [UpdatedAt]      datetimeoffset    NOT NULL,
        [CompletedAt]    datetimeoffset    NULL,
        [FailedAt]       datetimeoffset    NULL,
        [Result]         nvarchar(max)     NULL,
        [Error]          nvarchar(max)     NULL,

        CONSTRAINT [PK_Jobs] PRIMARY KEY CLUSTERED ([JobId])
    );
END;
GO

-- 4. Index on State — used for listing/filtering jobs by status
IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'[dbo].[Jobs]')
      AND name = N'IX_Jobs_State'
)
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Jobs_State]
        ON [dbo].[Jobs] ([State]);
END;
GO

-- 5. Index on CreatedAt — used for ordering jobs chronologically
IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'[dbo].[Jobs]')
      AND name = N'IX_Jobs_CreatedAt'
)
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Jobs_CreatedAt]
        ON [dbo].[Jobs] ([CreatedAt] DESC);
END;
GO
