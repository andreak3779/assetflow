namespace AssetFlow.Domain.Exceptions;

public class InvalidStatusTransitionException : DomainException
{
    public InvalidStatusTransitionException()
        : base("Invalid status transition")
    {
    }
    public InvalidStatusTransitionException(string message) : base(message)
    {
    }

    public InvalidStatusTransitionException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
