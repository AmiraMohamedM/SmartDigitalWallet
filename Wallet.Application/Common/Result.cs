namespace Wallet.Application.Common;

public class Result
{
    public bool Succeeded { get; protected set; }
    public string? Error { get; protected set; }
    public string? ErrorCode { get; protected set; }

    public static Result Success() => new() { Succeeded = true };

    public static Result Failure(string error, string? errorCode = null) =>
        new() { Succeeded = false, Error = error, ErrorCode = errorCode };
}

public class Result<T> : Result
{
    public T? Data { get; private set; }

    public static Result<T> Success(T data) =>
        new() { Succeeded = true, Data = data };

    public new static Result<T> Failure(string error, string? errorCode = null) =>
        new() { Succeeded = false, Error = error, ErrorCode = errorCode };
}
