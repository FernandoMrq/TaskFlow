namespace TaskManager.Application.Common;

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
