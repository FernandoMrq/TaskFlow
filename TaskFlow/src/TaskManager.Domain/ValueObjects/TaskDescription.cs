using TaskManager.Domain;

namespace TaskManager.Domain.ValueObjects;

public sealed class TaskDescription : ValueObject
{
    public string? Value { get; }

    private const int MaxLength = 2000;

    private TaskDescription(string? value)
    {
        Value = value;
    }

    public static TaskDescription Create(string? value)
    {
        if (value is not null && value.Length > MaxLength)
        {
            throw new DomainException($"Task description cannot exceed {MaxLength} characters.");
        }

        return new TaskDescription(value?.Trim());
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value ?? string.Empty;
    }
}
