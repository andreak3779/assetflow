using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Commands;
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Interfaces;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Files a new <see cref="Domain.Entities.AssetIssue"/> against an asset.
/// The issue starts in <c>Open</c> status and can transition through
/// <c>InProgress</c> -> <c>Resolved</c> -> <c>Closed</c> via
/// <see cref="UpdateIssueStatusHandler"/>.
/// </summary>
public class CreateAssetIssueHandler : IRequestHandler<CreateAssetIssueCommand, Guid>
{
    private readonly IUnitOfWork _uow;
    private readonly IDateTimeProvider _clock;

    public CreateAssetIssueHandler(IUnitOfWork uow, IDateTimeProvider clock)
    {
        _uow = uow;
        _clock = clock;
    }

    public async Task<Guid> Handle(CreateAssetIssueCommand request, CancellationToken cancellationToken)
    {
        var assetExists = await _uow.Assets.GetByIdAsync(request.AssetId, cancellationToken);
        if (assetExists is null)
            throw new KeyNotFoundException($"Asset {request.AssetId} not found.");

        // Reporter employee must exist — the FK is enforced on the
        // SQLite fallback and (naturally) on Cosmos via document
        // presence. Surfacing this as a 404 keeps the contract
        // consistent with the missing-asset case above.
        var reporterExists = await _uow.Employees
            .GetByIdAsync(request.ReportedByEmployeeId, cancellationToken);
        if (reporterExists is null)
            throw new KeyNotFoundException(
                $"Employee {request.ReportedByEmployeeId} not found.");

        var issue = AssetIssue.Create(
            request.AssetId,
            request.ReportedByEmployeeId,
            request.Title,
            request.Description,
            request.Priority,
            _clock);

        await _uow.AssetIssues.AddAsync(issue, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return issue.Id;
    }
}