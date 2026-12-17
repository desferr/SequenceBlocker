namespace SequenceBlocker.Core.Common;

public sealed class OperationResult
{
    public bool IsSuccess { get; }
    public string? Error { get; }

    private OperationResult(bool isSuccess, string? error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public static OperationResult Ok() => new(true, null);
    public static OperationResult Fail(string error) => new(false, Guard.NotBlank(error, nameof(error)));
}

public sealed class OperationResult<T>
{
    public bool IsSuccess { get; }
    public string? Error { get; }
    public T Value { get; }

    private OperationResult(bool isSuccess, string? error, T value)
    {
        IsSuccess = isSuccess;
        Error = error;
        Value = value;
    }

    public static OperationResult<T> Ok(T value) => new(true, null, value);
    public static OperationResult<T> Fail(string error) => new(false, Guard.NotBlank(error, nameof(error)), default!);
}