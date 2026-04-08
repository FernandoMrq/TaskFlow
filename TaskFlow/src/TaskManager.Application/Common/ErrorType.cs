namespace TaskManager.Application.Common;

/// <summary>
/// Maps application failures to HTTP semantics via <see cref="AppError"/>; see API <c>ResultExtensions</c> for status codes.
/// </summary>
public enum ErrorType
{
    /// <summary>404 — resource missing or not visible to the caller (e.g. other user&apos;s task).</summary>
    NotFound,

    /// <summary>409 — duplicate or conflicting state (e.g. email already registered).</summary>
    Conflict,

    /// <summary>401 — authentication failed or credentials invalid.</summary>
    Unauthorized,

    /// <summary>400 — malformed input or validation failure.</summary>
    Validation,

    /// <summary>422 — business rule violation from the domain layer.</summary>
    DomainRule
}
