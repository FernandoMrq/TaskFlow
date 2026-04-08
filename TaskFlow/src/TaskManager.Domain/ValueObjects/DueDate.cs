using TaskManager.Domain;

namespace TaskManager.Domain.ValueObjects;

public sealed class DueDate : ValueObject
{
    public DateTime Value { get; }

    private DueDate(DateTime value)
    {
        Value = value;
    }

    /// <summary>
    /// For create/update — rejects due dates before the client's calendar "today".
    /// <paramref name="clientTimezoneOffsetMinutes"/> must be JavaScript <c>Date.getTimezoneOffset()</c>
    /// when the client is a browser; when null, "today" is the UTC calendar date (API default).
    /// </summary>
    public static DueDate? CreateForNew(DateTime? value, int? clientTimezoneOffsetMinutes = null)
    {
        if (value is null)
        {
            return null;
        }

        var dueDay = DateOnly.FromDateTime(ToUtc(value.Value));
        var today = ClientCalendarToday(DateTime.UtcNow, clientTimezoneOffsetMinutes);

        if (dueDay < today)
        {
            throw new DomainException("Due date cannot be in the past.");
        }

        return new DueDate(value.Value);
    }

    private static DateTime ToUtc(DateTime dt) =>
        dt.Kind switch
        {
            DateTimeKind.Utc => dt,
            DateTimeKind.Local => dt.ToUniversalTime(),
            _ => DateTime.SpecifyKind(dt, DateTimeKind.Utc),
        };

    /// <summary>Calendar date in the client's zone: local ≈ UTC - offset (JS getTimezoneOffset convention).</summary>
    internal static DateOnly ClientCalendarToday(DateTime utcNow, int? clientTimezoneOffsetMinutes)
    {
        if (clientTimezoneOffsetMinutes is null)
        {
            return DateOnly.FromDateTime(utcNow);
        }

        return DateOnly.FromDateTime(utcNow.AddMinutes(-clientTimezoneOffsetMinutes.Value));
    }

    /// <summary>For rehydration from persistence — accepts any date.</summary>
    public static DueDate? Reconstitute(DateTime? value)
        => value is null ? null : new DueDate(value.Value);

    public bool IsOverdue => Value.Date < DateTime.UtcNow.Date;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}
