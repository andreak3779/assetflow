using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Query handler for a paged list of asset issues, optionally filtered by
/// status and asset id. Both the filter and the paging are pushed into
/// the repository (bug #6): the handler previously loaded every matching
/// row into memory and then paged in-process, which made
/// <c>GetIssuesQueryValidator.MaxPageSize</c> effectively useless.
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

        // Single round-trip pair: one count, one page. Both run at the store
        // (EF translates the Skip/Take to the provider's native pagination).
        var total = await _uow.AssetIssues.GetFilteredCountAsync(
            request.Status, request.AssetId, cancellationToken);
        var issues = await _uow.AssetIssues.GetFilteredPagedAsync(
            request.Status, request.AssetId, page, size, cancellationToken);

        var items = issues
            .Select(i => new AssetIssueDto(
                i.Id,
                i.AssetId,
                i.ReportedByEmployeeId,
                i.Title,
                i.Description,
                i.Priority,
                i.Status.ToString(),
                i.ResolvedByUserId,
                i.ReportedAt,
                i.ResolvedAt,
                i.ClosedAt,
                i.ResolutionNotes))
            .ToList();

        return new PagedResultDto<AssetIssueDto>(items, total, page, size);
    }
}