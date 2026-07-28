using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Query handler for a paged list of asset issues, optionally filtered by
/// status and asset id. Uses the repository's <c>GetAllAsync</c> /
/// <c>GetByAssetIdAsync</c> methods depending on the filter combination.
/// </summary>
public class GetIssuesHandler : IRequestHandler<GetIssuesQuery, PagedResultDto<AssetIssueDto>>
{
    private readonly IUnitOfWork _uow;

    public GetIssuesHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<PagedResultDto<AssetIssueDto>> Handle(
        GetIssuesQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.PageNumber);
        var size = Math.Clamp(request.PageSize, 1, 200);

        // Pick the narrowest repository method based on the filter combination.
        IReadOnlyList<Domain.Entities.AssetIssue> issues = request.AssetId is { } assetId
            ? await _uow.AssetIssues.GetByAssetIdAsync(assetId, cancellationToken)
            : await _uow.AssetIssues.GetAllAsync(request.Status, cancellationToken);

        // If a status filter was given and we used GetByAssetId, we still need to filter
        // by status (the per-asset method doesn't take a status filter).
        if (request.Status is { } status && request.AssetId is not null)
            issues = issues.Where(i => i.Status == status).ToList();

        var total = issues.Count;
        var items = issues
            .Skip((page - 1) * size)
            .Take(size)
            .Select(i => new AssetIssueDto(
                i.Id, i.AssetId, i.ReportedBy, i.Description,
                i.Status.ToString(), i.ReportedAt, i.ResolvedAt, i.ClosedAt,
                i.ResolutionNotes))
            .ToList();

        return new PagedResultDto<AssetIssueDto>(items, total, page, size);
    }
}