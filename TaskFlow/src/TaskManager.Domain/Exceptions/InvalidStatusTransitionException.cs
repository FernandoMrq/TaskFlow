using DomainTaskStatus = TaskManager.Domain.ValueObjects.TaskStatus;

namespace TaskManager.Domain;

public sealed class InvalidStatusTransitionException : DomainException
{
    public InvalidStatusTransitionException(DomainTaskStatus from, DomainTaskStatus to)
        : base($"Cannot transition task status from '{from}' to '{to}'.")
    {
        From = from;
        To = to;
    }

    public DomainTaskStatus From { get; }

    public DomainTaskStatus To { get; }
}
