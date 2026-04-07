namespace TaskManager.Domain;

public sealed record TaskEventLogEntry(
    Guid TaskId,
    Guid UserId,
    string EventType,
    string PayloadJson,
    DateTimeOffset OccurredAt);
