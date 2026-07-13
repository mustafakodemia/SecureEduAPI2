namespace SecureEduApi.Common.Result;

/// <summary>
/// Represents the outcome of an operation that does not return a value.
/// A result is either a success or a failure carrying a safe error code and message.
/// </summary>
public sealed class Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public string? ErrorCode { get; }
    public string? ErrorMessage { get; }
    public int? StatusCode { get; }

    private Result(bool isSuccess, string? errorCode, string? errorMessage, int? statusCode)
    {
        IsSuccess = isSuccess;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
        StatusCode = statusCode;
    }

    public static Result Success() => new(true, null, null, null);

    public static Result Failure(string errorCode, string errorMessage, int statusCode = 400)
        => new(false, errorCode, errorMessage, statusCode);

    public static Result<T> Success<T>(T value) => Result<T>.Success(value);

    public static Result<T> Failure<T>(string errorCode, string errorMessage, int statusCode = 400)
        => Result<T>.Failure(errorCode, errorMessage, statusCode);
}

/// <summary>
/// Represents the outcome of an operation that returns a value of type <typeparamref name="T"/>.
/// </summary>
public sealed class Result<T>
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public T? Value { get; }
    public string? ErrorCode { get; }
    public string? ErrorMessage { get; }
    public int? StatusCode { get; }

    private Result(bool isSuccess, T? value, string? errorCode, string? errorMessage, int? statusCode)
    {
        IsSuccess = isSuccess;
        Value = value;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
        StatusCode = statusCode;
    }

    public static Result<T> Success(T value) => new(true, value, null, null, null);

    public static Result<T> Failure(string errorCode, string errorMessage, int statusCode = 400)
        => new(false, default, errorCode, errorMessage, statusCode);

    public static implicit operator Result<T>(Result result)
        => new(result.IsSuccess, default, result.ErrorCode, result.ErrorMessage, result.StatusCode);
}
