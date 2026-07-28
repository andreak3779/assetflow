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
    public bool IsActive => ReturnedAt is null;

    private AssetAssignment() { }

    public AssetAssignment(
        Guid assetId,
        Guid employeeId,
        string assignedByUserId,
        IDateTimeProvider dateTimeProvider)
    {
        Id = Guid.NewGuid();
        AssetId = assetId;
        EmployeeId = employeeId;
        AssignedByUserId = assignedByUserId;
        AssignedAt = dateTimeProvider.UtcNow;
    }


    public void Return(string returnedByUserId, IDateTimeProvider dateTimeProvider)
    {
        if (!IsActive)
            throw new InvalidOperationException("Assignment is already returned.");

        ReturnedAt = dateTimeProvider.UtcNow;
        ReturnedByUserId = returnedByUserId;
    }

    public void Close(string returnedByUserId, IDateTimeProvider dateTimeProvider)
    {
        if (!IsActive)
            throw new InvalidOperationException("Assignment is already closed.");

        ReturnedAt = dateTimeProvider.UtcNow;
        ReturnedByUserId = returnedByUserId;
    }
    public static AssetAssignment Create(Guid assetId, Guid employeeId, string assignedByUserId, IDateTimeProvider dateTimeProvider)
    {
        return new AssetAssignment(
        assetId,
        employeeId,
        assignedByUserId,
        dateTimeProvider);
    }
}