namespace Babelsubs.Application.Common;

public abstract record Result<T>
{
    private Result() { }

    private sealed record Success(T Value) : Result<T>;

    private sealed record Failure(Error Error) : Result<T>;

    public static Result<T> Ok(T value)
        => new Success(value);

    public static Result<T> Fail(Error error)
        => new Failure(error);

    public TResult Match<TResult>(
        Func<T, TResult> onSuccess,
        Func<Error, TResult> onFailure)
    {
        return this switch
        {
            Success success => onSuccess(success.Value),
            Failure failure => onFailure(failure.Error),
            _ => throw new InvalidOperationException(
                "Unknown result type.")
        };
    }
}