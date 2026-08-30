using AssetFlow.Domain.Exceptions;
using AssetFlow.Domain.Interfaces;

namespace AssetFlow.Domain.Entities;

public class AssetAssignment
{
    public Guid Id { get; private set; }
    public Guid AssetId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public string AssignedByUserId { get; private set; } = string.Empty;
    public DateTimeOffset AssignedAt { get; private set; }
    public DateTimeOffset? ReturnedAt { get; private set; }
    public string? ReturnedByUserId { get; private set; }
    /// <summary>
    /// Optional free-form notes recorded at the time of assignment
    /// (e.g. "assigned to replace failed laptop AST-00012").
    /// Append-only: settable at construction only, mutable thereafter
    /// to preserve the audit trail. The plan's audit-trail rule
    /// ("never delete assignment rows") extends to <em>fields on</em>
    /// those rows.
    /// </summary>
    public string? Notes { get; private set; }
    public bool IsActive => ReturnedAt is null;

    private AssetAssignment() { }

    public AssetAssignment(
        Guid assetId,
        Guid employeeId,
        string assignedByUserId,
        IDateTimeProvider dateTimeProvider,
        string? notes = null)
    {
        Id = Guid.NewGuid();
        AssetId = assetId;
        EmployeeId = employeeId;
        AssignedByUserId = assignedByUserId;
        AssignedAt = dateTimeProvider.UtcNow;
        Notes = notes;
    }


    public void Return(string returnedByUserId, IDateTimeProvider dateTimeProvider)
    {
        if (!IsActive)
            throw new AssignmentAlreadyReturnedException(Id);

        ReturnedAt = dateTimeProvider.UtcNow;
        ReturnedByUserId = returnedByUserId;
    }

    public static AssetAssignment Create(
        Guid assetId,
        Guid employeeId,
        string assignedByUserId,
        IDateTimeProvider dateTimeProvider,
        string? notes = null)
    {
        return new AssetAssignment(assetId, employeeId, assignedByUserId, dateTimeProvider, notes);
    }
}