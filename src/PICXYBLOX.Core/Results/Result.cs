namespace PICXYBLOX.Core.Results;

public class Result
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public Exception? Error { get; init; }

    public static Result Ok(string message = "OK") => new() { Success = true, Message = message };
    public static Result Fail(string message, Exception? error = null) => new() { Success = false, Message = message, Error = error };
    public static Result<T> Ok<T>(T value, string message = "OK") => new() { Success = true, Value = value, Message = message };
    public static Result<T> Fail<T>(string message, Exception? error = null) => new() { Success = false, Message = message, Error = error };
}

public class Result<T> : Result
{
    public T? Value { get; init; }
}
