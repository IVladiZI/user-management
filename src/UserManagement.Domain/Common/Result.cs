namespace UserManagement.Domain.Common;

public sealed class Result<T, TError>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public TError? Error { get; }

    private Result(T value) { IsSuccess = true; Value = value; Error = default; }
    private Result(TError error) { IsSuccess = false; Value = default; Error = error; }

    public static Result<T, TError> Ok(T value) => new(value);
    public static Result<T, TError> Fail(TError error) => new(error);
}