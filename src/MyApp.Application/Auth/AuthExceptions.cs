namespace MyApp.Application.Auth;

public sealed class AuthenticationFailedException : Exception
{
    public AuthenticationFailedException()
        : base("Authentication failed.")
    {
    }
}

public sealed class RequestValidationException(
    IReadOnlyDictionary<string, string[]> errors) : Exception("The request is invalid.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}
