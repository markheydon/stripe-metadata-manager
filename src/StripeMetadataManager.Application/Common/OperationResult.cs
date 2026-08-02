namespace StripeMetadataManager.Application.Common;

public sealed class UserError
{
    public required string Code { get; init; }
    public required string Message { get; init; }
    public IReadOnlyList<string>? Details { get; init; }
}

public sealed class OperationResult<T>
{
    public bool Succeeded { get; init; }
    public T? Value { get; init; }
    public UserError? Error { get; init; }

    public static OperationResult<T> Success(T value) => new() { Succeeded = true, Value = value };

    public static OperationResult<T> Failure(UserError error) => new() { Succeeded = false, Error = error };
}

public sealed class OperationResult
{
    public bool Succeeded { get; init; }
    public UserError? Error { get; init; }

    public static OperationResult Success() => new() { Succeeded = true };

    public static OperationResult Failure(UserError error) => new() { Succeeded = false, Error = error };
}
