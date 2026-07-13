namespace SecureEduApi.Common.Exceptions;

/// <summary>
/// Base class for all SecureEdu application exceptions. Carries a safe, client-facing
/// error code and message. Never include secrets, stack traces or internal details.
/// </summary>
public abstract class SecureEduException : Exception
{
    public string ErrorCode { get; }
    public int StatusCode { get; }

    protected SecureEduException(string errorCode, string message, int statusCode)
        : base(message)
    {
        ErrorCode = errorCode;
        StatusCode = statusCode;
    }
}

public sealed class ValidationException : SecureEduException
{
    public IReadOnlyCollection<ValidationError> Errors { get; }

    public ValidationException(string errorCode, string message, IReadOnlyCollection<ValidationError>? errors = null)
        : base(errorCode, message, 422)
    {
        Errors = errors ?? Array.Empty<ValidationError>();
    }
}

public sealed class AuthenticationException : SecureEduException
{
    public AuthenticationException(string errorCode, string message) : base(errorCode, message, 401)
    {
    }
}

public sealed class AuthorizationException : SecureEduException
{
    public AuthorizationException(string errorCode, string message) : base(errorCode, message, 403)
    {
    }
}

public sealed class NotFoundException : SecureEduException
{
    public NotFoundException(string errorCode, string message) : base(errorCode, message, 404)
    {
    }
}

public sealed class ConflictException : SecureEduException
{
    public ConflictException(string errorCode, string message) : base(errorCode, message, 409)
    {
    }
}

public sealed class RateLimitException : SecureEduException
{
    public RateLimitException(string errorCode, string message) : base(errorCode, message, 429)
    {
    }
}

public sealed class DomainException : SecureEduException
{
    public DomainException(string errorCode, string message) : base(errorCode, message, 400)
    {
    }
}

public sealed class ValidationError
{
    public string PropertyName { get; }
    public string Message { get; }
    public string? AttemptedValue { get; }

    public ValidationError(string propertyName, string message, string? attemptedValue = null)
    {
        PropertyName = propertyName;
        Message = message;
        AttemptedValue = attemptedValue;
    }
}
