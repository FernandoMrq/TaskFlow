-- ============================================================================
-- 003_CreateEventLogTable.sql
-- ----------------------------------------------------------------------------
-- Append-only log of domain events (task lifecycle and user registration). task_id is NULL when the event is not task-scoped.
-- Populated from CompositeDomainEventDispatcher (SQL append) alongside Orleans stream fan-out;
-- complements in-memory/stream processing and supports SQL-side inspection.
--
-- Not a replacement for grain state or the tasks table — see dual-write notes
-- in application handlers and README.
-- ============================================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'task_event_log')
BEGIN
    CREATE TABLE task_event_log (
        id              UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
        task_id         UNIQUEIDENTIFIER NULL,
        user_id         UNIQUEIDENTIFIER NOT NULL,
        event_type      NVARCHAR(100)    NOT NULL,
        payload         NVARCHAR(MAX)    NOT NULL,
        occurred_at     DATETIMEOFFSET   NOT NULL DEFAULT SYSDATETIMEOFFSET()
    );

    CREATE INDEX IX_event_log_task_id ON task_event_log(task_id);
    CREATE INDEX IX_event_log_user_id ON task_event_log(user_id);
END;
