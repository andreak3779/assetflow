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

        var issue = AssetIssue.Create(
            request.AssetId,
            request.ReportedBy,
            request.Description,
            _clock);

        await _uow.AssetIssues.AddAsync(issue, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return issue.Id;
    }
}