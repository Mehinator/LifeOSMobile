namespace LifeOS.Application.Common;

public sealed record Error(string Code, string Message)
{
    public static readonly Error None = new(string.Empty, string.Empty);
}

public class Result
{
    protected Result(bool succeeded, Error error) { Succeeded = succeeded; Error = error; }
    public bool Succeeded { get; }
    public bool Failed => !Succeeded;
    public Error Error { get; }
    public static Result Success() => new(true, Error.None);
    public static Result Failure(string code, string message) => new(false, new Error(code, message));
}

public sealed class Result<T> : Result
{
    private Result(T? value, bool succeeded, Error error) : base(succeeded, error) => Value = value;
    public T? Value { get; }
    public static Result<T> Success(T value) => new(value, true, Error.None);
    public new static Result<T> Failure(string code, string message) => new(default, false, new Error(code, message));
}
