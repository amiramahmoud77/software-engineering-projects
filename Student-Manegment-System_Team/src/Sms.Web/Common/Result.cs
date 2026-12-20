namespace Sms.Web.Common;

public class Result
{
    public bool IsSuccess { get; init; }

    public string? Error { get; init; }

    public static Result Success()
    {
        return new Result { IsSuccess = true };
    }

    public static Result Failure(string error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        return new Result { IsSuccess = false, Error = error };
    }
}

public sealed class Result<T> : Result
{
    public T? Value { get; init; }

    public static Result<T> Success(T value)
    {
        return new Result<T> { IsSuccess = true, Value = value };
    }

    public static new Result<T> Failure(string error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        return new Result<T> { IsSuccess = false, Error = error };
    }
}
