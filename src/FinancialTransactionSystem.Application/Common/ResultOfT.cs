namespace FinancialTransactionSystem.Application.Common;

public sealed class Result<T> : Result
{
    private Result(T? value, Error? error) : base(error)
    {
        Value = value;
    }

    public T? Value { get; }

    public static Result<T> Success(T value) => new(value, null);

    public static Result<T> Failure(Error error) => new(default, error);
}
