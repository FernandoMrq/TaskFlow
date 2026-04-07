IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'tasks')
BEGIN
    CREATE TABLE tasks (
        id              UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        title           NVARCHAR(200)    NOT NULL,
        description     NVARCHAR(2000)   NULL,
        status          NVARCHAR(20)     NOT NULL DEFAULT 'Todo',
        due_date        DATETIMEOFFSET   NULL,
        user_id         UNIQUEIDENTIFIER NOT NULL,
        is_deleted      BIT              NOT NULL DEFAULT 0,
        created_at      DATETIMEOFFSET   NOT NULL DEFAULT SYSDATETIMEOFFSET(),
        updated_at      DATETIMEOFFSET   NOT NULL DEFAULT SYSDATETIMEOFFSET(),
        CONSTRAINT FK_tasks_users FOREIGN KEY (user_id)
            REFERENCES users(id) ON DELETE CASCADE
    );

    CREATE INDEX IX_tasks_user_id        ON tasks(user_id)          WHERE is_deleted = 0;
    CREATE INDEX IX_tasks_user_status    ON tasks(user_id, status)  WHERE is_deleted = 0;
    CREATE INDEX IX_tasks_due_date       ON tasks(due_date)         WHERE is_deleted = 0;
END;
