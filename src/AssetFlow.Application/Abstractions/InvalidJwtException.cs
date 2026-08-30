namespace AssetFlow.Application.Abstractions;

/// <summary>
/// Thrown by <see cref="IJwtService.ValidateAccessToken"/> when the
/// supplied token is malformed, expired, or fails signature validation.
/// Mapped to HTTP 401 by the global exception handler.
/// </summary>
public class InvalidJwtException : Exception
{
    public InvalidJwtException(string message) : base(message) { }
    public InvalidJwtException(string message, Exception inner) : base(message, inner) { }
}