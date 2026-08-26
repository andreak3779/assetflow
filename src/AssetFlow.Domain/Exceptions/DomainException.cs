namespace AssetFlow.Domain.Exceptions;

/// <summary>
/// Base class for all domain-level exceptions thrown by entities and
/// domain services. The global API exception middleware (P0.2) maps
/// this hierarchy to HTTP 409 Conflict.
/// </summary>
public abstract class DomainException : Exception
{
    protected DomainException() : base() { }
    protected DomainException(string message) : base(message) { }
    protected DomainException(string message, Exception innerException)
        : base(message, innerException) { }
}
