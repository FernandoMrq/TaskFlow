using TaskManager.Domain;

namespace TaskManager.Domain.ValueObjects;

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

    /// <summary>Canonical status name (e.g. Todo, InProgress, Done).</summary>
    public string Value => _value;

    public static IReadOnlyList<TaskStatus> AllValues => Defined;

    public static TaskStatus From(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException("Task status value is required.");
        }

        foreach (var status in Defined)
        {
            if (string.Equals(status._value, value, StringComparison.Ordinal))
            {
                return status;
            }
        }

        throw new DomainException($"Unknown task status: '{value}'.");
    }

    /// <summary>Returns false if <paramref name="value"/> is null, empty, or not a defined status.</summary>
    public static bool TryFrom(string? value, out TaskStatus? status)
    {
        status = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        foreach (var s in Defined)
        {
            if (string.Equals(s._value, value, StringComparison.Ordinal))
            {
                status = s;
                return true;
            }
        }

        return false;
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
