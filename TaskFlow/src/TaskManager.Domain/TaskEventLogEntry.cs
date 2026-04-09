namespace TaskManager.Domain;

/// <param name="TaskId">Set when the event refers to a task; null for user-only events (e.g. registration).</param>
public sealed record TaskEventLogEntry(
    Guid? TaskId,
    Guid UserId,
    string EventType,
    string PayloadJson,
    DateTimeOffset OccurredAt);
