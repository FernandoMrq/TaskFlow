using TaskManager.Domain;

namespace TaskManager.Domain.ValueObjects;

public sealed class DueDate : ValueObject
{
    public DateTime Value { get; }

    private DueDate(DateTime value)
    {
        Value = value;
    }

    /// <summary>Para criação/update — rejeita datas no passado (comparando apenas a data UTC).</summary>
    public static DueDate? CreateForNew(DateTime? value)
    {
        if (value is null)
        {
            return null;
        }

        if (value.Value.Date < DateTime.UtcNow.Date)
        {
            throw new DomainException("Due date cannot be in the past.");
        }

        return new DueDate(value.Value);
    }

    /// <summary>Para reconstituição do banco — aceita qualquer data.</summary>
    public static DueDate? Reconstitute(DateTime? value)
        => value is null ? null : new DueDate(value.Value);

    public bool IsOverdue => Value.Date < DateTime.UtcNow.Date;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}
