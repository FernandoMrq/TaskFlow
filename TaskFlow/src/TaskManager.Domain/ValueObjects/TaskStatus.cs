using TaskManager.Domain;

namespace TaskManager.Domain.ValueObjects;

/// <summary>
/// Represents a task lifecycle status and enforces allowed transitions.
/// </summary>
/// <remarks>
/// State machine (from <see cref="CanTransitionTo"/>):
/// <list type="bullet">
/// <item><description>Todo → InProgress ✓</description></item>
/// <item><description>Todo → Done ✗ (must go through InProgress)</description></item>
/// <item><description>InProgress → Done ✓</description></item>
/// <item><description>InProgress → Todo ✓ (reopen)</description></item>
/// <item><description>Done → * ✗ (terminal)</description></item>
/// </list>
/// </remarks>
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

    /// <summary>Canonical status name (Todo, InProgress, or Done).</summary>
    public string Value => _value;

    /// <summary>All defined statuses in a fixed order.</summary>
    public static IReadOnlyList<TaskStatus> AllValues => Defined;

    /// <summary>Parses a persisted or API status string; throws <see cref="DomainException"/> if unknown.</summary>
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

    /// <summary>
    /// Returns whether <paramref name="target"/> is a valid next state from this status.
    /// </summary>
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
