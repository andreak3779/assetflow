using AssetFlow.Application.Dtos;
using AssetFlow.Domain.Enums;
using MediatR;

namespace AssetFlow.Application.Queries;

/// <summary>
/// Query to fetch a single asset by id. (Handler implementation: Week 3.)
/// </summary>
public record GetAssetByIdQuery(Guid AssetId) : IRequest<AssetDetailDto?>;

/// <summary>
/// Query to fetch a paged list of assets, optionally filtered by status and category.
/// (Handler implementation: Week 3.)
/// </summary>
public record GetAssetsQuery(
    AssetStatus? Status,
    Guid? CategoryId,
    int PageNumber,
    int PageSize) : IRequest<PagedResultDto<AssetDto>>;

/// <summary>
/// Query to fetch a paged list of asset issues. (Handler: Week 3.)
/// </summary>
public record GetIssuesQuery(
    AssetIssueStatus? Status,
    Guid? AssetId,
    int PageNumber,
    int PageSize) : IRequest<PagedResultDto<AssetIssueDto>>;

/// <summary>
/// Query to fetch the dashboard summary. (Handler: Week 3.)
/// </summary>
public record GetDashboardSummaryQuery : IRequest<DashboardSummaryDto>;