namespace Product.Application.Common;

public enum OperationErrorCode
{
    None,
    Validation,
    NotFound,
    Conflict,
    DependencyExists,
    InsufficientStock,
    Persistence
}

public sealed record OperationError(OperationErrorCode Code, string Message);

public sealed class OperationResult<T>
{
    private OperationResult(bool isSuccess, T? value, OperationError? error)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
    }

    public bool IsSuccess { get; }
    public T? Value { get; }
    public OperationError? Error { get; }

    public static OperationResult<T> Success(T value) => new(true, value, null);

    public static OperationResult<T> Failure(OperationErrorCode code, string message) =>
        new(false, default, new OperationError(code, message));
}

public static class OperationResult
{
    public static OperationResult<bool> Success() => OperationResult<bool>.Success(true);

    public static OperationResult<bool> Failure(OperationErrorCode code, string message) =>
        OperationResult<bool>.Failure(code, message);
}
