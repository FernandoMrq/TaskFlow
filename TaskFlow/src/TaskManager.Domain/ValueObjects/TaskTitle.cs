using TaskManager.Domain;

namespace TaskManager.Domain.ValueObjects;

public sealed class TaskTitle : ValueObject
{
    public string Value { get; }

    private const int MaxLength = 200;

    private TaskTitle(string value)
    {
        Value = value;
    }

    public static TaskTitle Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException("Task title is required.");
        }

        if (value.Length > MaxLength)
        {
            throw new DomainException($"Task title cannot exceed {MaxLength} characters.");
        }

        return new TaskTitle(value.Trim());
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}
