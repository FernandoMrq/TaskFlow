namespace TaskManager.Application.Common;

/// <summary>
/// Represents the outcome of an operation with no return value: success or an <see cref="AppError"/>.
/// </summary>
public sealed class Result
{
    public AppError? Error { get; }

    public bool IsSuccess => Error is null;

    private Result(AppError? error)
    {
        Error = error;
    }

    public static Result Ok() => new(null);

    public static Result Fail(AppError error) => new(error);
}

/// <summary>
/// Represents the outcome of an operation that succeeds with <typeparamref name="T"/> or fails with an <see cref="AppError"/>.
/// </summary>
/// <remarks>
/// Used in the Application layer to avoid throwing on the happy path. Domain exceptions from aggregates are caught
/// at handler boundaries and mapped to <see cref="AppError.DomainRule"/> (HTTP 422 from the API).
/// </remarks>
/// <typeparam name="T">The success payload type.</typeparam>
public sealed class Result<T>
{
    public T? Value { get; }

    public AppError? Error { get; }

    public bool IsSuccess => Error is null;

    private Result(T value)
    {
        Value = value;
    }

    private Result(AppError error)
    {
        Error = error;
    }

    public static Result<T> Ok(T value) => new(value);

    public static Result<T> Fail(AppError error) => new(error);
}
