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
        // Validation lives in GetIssuesQueryValidator (see Application/Validators).
        // Pipeline behaviour runs validators before the handler — invalid input
        // throws FluentValidation.ValidationException and never reaches us.
        var page = request.PageNumber;
        var size = request.PageSize;

        // Pick the narrowest repository method based on the filter combination.
        // When both assetId and status are supplied, the new combined method pushes
        // the filter into SQL; otherwise we use the existing single-filter methods.
        IReadOnlyList<Domain.Entities.AssetIssue> issues =
            (request.AssetId, request.Status) switch
            {
                ({ } assetId, { } status) =>
                    await _uow.AssetIssues.GetByAssetIdAndStatusAsync(assetId, status, cancellationToken),
                ({ } assetId, null) =>
                    await _uow.AssetIssues.GetByAssetIdAsync(assetId, cancellationToken),
                (null, { } status) =>
                    await _uow.AssetIssues.GetAllAsync(status, cancellationToken),
                (null, null) =>
                    await _uow.AssetIssues.GetAllAsync(null, cancellationToken),
            };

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