using AssetFlow.Application.Queries;
using FluentValidation;

namespace AssetFlow.Application.Validators;

/// <summary>
/// P3.1.b validator: <c>WithinDays</c> must be a positive window no
/// larger than one year. Negative windows are nonsensical (a "30 days
/// ago" warranty report is an audit log, not a forward-looking report),
/// and a >365 day window is almost always a misuse (the caller wants
/// the full fleet, which is <c>/api/reports/assets-by-status</c>).
/// </summary>
public class GetWarrantyExpiringReportValidator
    : AbstractValidator<GetWarrantyExpiringReportQuery>
{
    public GetWarrantyExpiringReportValidator()
    {
        RuleFor(q => q.WithinDays)
            .InclusiveBetween(1, 365)
            .WithMessage("WithinDays must be between 1 and 365.");
    }
}
