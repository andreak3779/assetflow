namespace AssetFlow.Domain.Exceptions;

/// <summary>
/// Thrown by <see cref="Entities.AssetAssignment.Return"/> when a caller
/// tries to close an assignment that is already closed. The previous
/// implementation threw <see cref="InvalidOperationException"/>, which
/// broke the symmetry with the other domain transitions (bug #8) and
/// would have forced the global exception middleware to special-case
/// the type. The new exception derives from
/// <see cref="DomainException"/> so it maps to HTTP 409 Conflict via
/// the P0.2 middleware.
/// </summary>
public class AssignmentAlreadyReturnedException : DomainException
{
    public Guid AssignmentId { get; }

    public AssignmentAlreadyReturnedException(Guid assignmentId)
        : base($"Assignment {assignmentId} has already been returned.")
    {
        AssignmentId = assignmentId;
    }
}
