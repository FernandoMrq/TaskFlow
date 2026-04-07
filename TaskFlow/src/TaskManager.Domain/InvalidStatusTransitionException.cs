namespace TaskManager.Domain;

public sealed class InvalidStatusTransitionException : DomainException
{
    public InvalidStatusTransitionException(TaskStatus from, TaskStatus to)
        : base($"Cannot transition task status from '{from}' to '{to}'.")
    {
        From = from;
        To = to;
    }

    public TaskStatus From { get; }

    public TaskStatus To { get; }
}
