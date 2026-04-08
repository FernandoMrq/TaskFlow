-- ============================================================================
-- 001_CreateUsersTable.sql
-- ----------------------------------------------------------------------------
-- Application table for registered users (credentials and profile fields).
-- Relational data for auth and as the parent of tasks.user_id; Orleans uses its
-- own system tables for clustering and grain storage.
--
-- Written by registration flows; not duplicated in grain state for the user record.
-- ============================================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'users')
BEGIN
    CREATE TABLE users (
        id              UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
        name            NVARCHAR(256)    NOT NULL,
        email           NVARCHAR(256)    NOT NULL,
        password_hash   NVARCHAR(MAX)    NOT NULL,
        created_at      DATETIMEOFFSET   NOT NULL DEFAULT SYSDATETIMEOFFSET(),
        updated_at      DATETIMEOFFSET   NOT NULL DEFAULT SYSDATETIMEOFFSET(),
        CONSTRAINT UQ_users_email UNIQUE (email)
    );
END;
