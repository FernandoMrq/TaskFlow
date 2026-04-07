namespace TaskManager.Domain;

public sealed class TaskStatus : ValueObject
{
    public static TaskStatus Todo { get; } = new(nameof(Todo));
    public static TaskStatus InProgress { get; } = new(nameof(InProgress));
    public static TaskStatus Done { get; } = new(nameof(Done));

    private static readonly TaskStatus[] Defined = { Todo, InProgress, Done };

    private readonly string _value;

    private TaskStatus(string value)
    {
        _value = value;
    }

    public static IReadOnlyList<TaskStatus> AllValues => Defined;

    public static TaskStatus From(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Task status value is required.", nameof(value));
        }

        foreach (var status in Defined)
        {
            if (string.Equals(status._value, value, StringComparison.Ordinal))
            {
                return status;
            }
        }

        throw new ArgumentException($"Unknown task status: '{value}'.", nameof(value));
    }

    public bool CanTransitionTo(TaskStatus target)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (ReferenceEquals(this, Todo))
        {
            return ReferenceEquals(target, InProgress);
        }

        if (ReferenceEquals(this, InProgress))
        {
            return ReferenceEquals(target, Todo) || ReferenceEquals(target, Done);
        }

        if (ReferenceEquals(this, Done))
        {
            return false;
        }

        return false;
    }

    public override string ToString() => _value;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return _value;
    }
}
