using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using AssetFlow.Domain.Interfaces;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// P3.1.b: warranty-expiring report. Resolves "today" from the injected
/// <see cref="IDateTimeProvider"/> so tests can advance the clock without
/// monkey-patching <c>DateTime.UtcNow</c>. Authorization (Admin or
/// Auditor) is enforced at the controller, not here.
/// </summary>
public class GetWarrantyExpiringReportHandler
    : IRequestHandler<GetWarrantyExpiringReportQuery, WarrantyExpiringReportDto>
{
    private readonly IUnitOfWork _uow;
    private readonly IDateTimeProvider _clock;

    public GetWarrantyExpiringReportHandler(IUnitOfWork uow, IDateTimeProvider clock)
    {
        _uow = uow;
        _clock = clock;
    }

    public async Task<WarrantyExpiringReportDto> Handle(
        GetWarrantyExpiringReportQuery request, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(_clock.UtcNow.UtcDateTime);

        var assets = await _uow.Assets.GetWarrantyExpiringAsync(today, request.WithinDays, cancellationToken);

        var rows = assets
            .Select(a => new WarrantyExpiringRowDto(
                a.Id,
                a.Tag.Value,
                a.Name,
                a.WarrantyExpiry!.Value,
                // DaysUntilExpiry is derived server-side so the UI doesn't
                // need to re-derive from a possibly-skewed client clock.
                // Math.Max guards against a date that slipped into the past
                // between the LINQ filter and the read (e.g. clock advanced
                // mid-request).
                Math.Max(0, a.WarrantyExpiry!.Value.DayNumber - today.DayNumber)))
            .ToList();

        return new WarrantyExpiringReportDto(request.WithinDays, rows);
    }
}
