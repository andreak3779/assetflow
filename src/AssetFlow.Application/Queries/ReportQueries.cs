using AssetFlow.Application.Dtos;
using MediatR;

namespace AssetFlow.Application.Queries;

/// <summary>
/// P3.1.a: returns a row-per-<c>AssetStatus</c> count of the entire asset
/// fleet. Backed by <c>IAssetRepository.GetCountByStatusAsync</c> which
/// seeds every enum value (so the UI always sees all five rows).
/// </summary>
public record GetAssetsByStatusReportQuery()
    : IRequest<AssetsByStatusReportDto>;
