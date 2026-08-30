namespace AssetFlow.Application.Abstractions;

/// <summary>
/// Thrown by <c>LoginCommand</c> / <c>RefreshTokenCommand</c> handlers on
/// invalid credentials. Mapped to HTTP 401 by the global exception handler.
/// </summary>
public class AuthenticationException : Exception
{
    public AuthenticationException(string message) : base(message) { }
    public AuthenticationException(string message, Exception inner) : base(message, inner) { }
}