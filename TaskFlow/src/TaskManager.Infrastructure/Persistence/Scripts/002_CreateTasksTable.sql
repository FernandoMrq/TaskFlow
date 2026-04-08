-- ============================================================================
-- 002_CreateTasksTable.sql
-- ----------------------------------------------------------------------------
-- Application table for tasks. Used together with Orleans TaskGrain persistence
-- in a dual-write strategy:
--   - Grain storage (Orleans) → fast activation and single-writer semantics per task id
--   - This table → listing, filtering, repository reads, and FK integrity to users
--
-- Both writes are coordinated from application handlers (e.g. create/update paths).
-- In production this pattern is often replaced by event sourcing or CQRS projections.
--
-- Soft delete via is_deleted and filtered indexes for common queries.
-- ============================================================================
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
