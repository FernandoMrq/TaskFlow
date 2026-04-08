-- ============================================================================
-- 000_CreateDatabase_TaskFlow.sql
-- ----------------------------------------------------------------------------
-- Creates the TaskFlow database when the migrator connects to master (no
-- Initial Catalog). First step in script ordering before 001+ application DDL.
-- Idempotent: no-op if the database already exists.
-- ============================================================================
IF DB_ID(N'TaskFlow') IS NULL
BEGIN
    DECLARE @sql NVARCHAR(MAX) = N'CREATE DATABASE TaskFlow';
    EXEC (@sql);
END
