namespace Retro.Application.Common;

public enum ResultError
{
    None,
    Invalid,
    NotFound,
    Conflict,
    Forbidden,
    Unauthorized
}

public sealed class Result<T>
{
    private Result(bool isSuccess, string? message, T? data, ResultError error)
    {
        IsSuccess = isSuccess;
        Message = message;
        Data = data;
        Error = error;
    }

    public bool IsSuccess { get; init; }

    public string? Message { get; init; }

    public T? Data { get; init; }

    public ResultError Error { get; init; }

    public static Result<T> Success(T? data) => new(true, null, data, ResultError.None);

    public static Result<T> Success(string? message, T? data = default) => new(true, message, data, ResultError.None);

    public static Result<T> Failure(string? message = null, ResultError error = ResultError.Invalid)
        => new(false, message, default, error);
}
