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
