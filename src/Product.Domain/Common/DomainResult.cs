namespace Product.Domain.Common;

public readonly record struct DomainResult(bool IsSuccess, string? Error)
{
    public static DomainResult Success() => new(true, null);

    public static DomainResult Failure(string error) => new(false, error);
}

public readonly record struct DomainResult<T>(bool IsSuccess, T? Value, string? Error)
{
    public static DomainResult<T> Success(T value) => new(true, value, null);

    public static DomainResult<T> Failure(string error) => new(false, default, error);
}
