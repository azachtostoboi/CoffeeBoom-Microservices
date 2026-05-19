namespace IdentityService.Application;

public sealed class AuthServiceResult<T>
{
    private AuthServiceResult(bool isSuccess, T? value, string? errorMessage)
    {
        IsSuccess = isSuccess;
        Value = value;
        ErrorMessage = errorMessage;
    }

    public bool IsSuccess { get; }

    public T? Value { get; }

    public string? ErrorMessage { get; }

    public static AuthServiceResult<T> Success(T value)
    {
        return new AuthServiceResult<T>(true, value, null);
    }

    public static AuthServiceResult<T> Failure(string errorMessage)
    {
        return new AuthServiceResult<T>(false, default, errorMessage);
    }
}
