namespace TaskManager.Application.Common;

/// <summary>
/// Typed application error paired with a message; carried in <see cref="Result"/> / <see cref="Result{T}"/> instead of exceptions on the happy path.
/// </summary>
public sealed record AppError(ErrorType Type, string Message)
{
    public static AppError NotFound(string message = "Resource not found.") =>
        new(ErrorType.NotFound, message);

    public static AppError Conflict(string message) =>
        new(ErrorType.Conflict, message);

    public static AppError Unauthorized(string message = "Invalid credentials.") =>
        new(ErrorType.Unauthorized, message);

    public static AppError Validation(string message) =>
        new(ErrorType.Validation, message);

    public static AppError DomainRule(string message) =>
        new(ErrorType.DomainRule, message);
}
