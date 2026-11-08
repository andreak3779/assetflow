using AssetFlow.Application.Commands;
using FluentValidation;

namespace AssetFlow.Application.Validators;

/// <summary>
/// Validates <see cref="CreateAssetIssueCommand"/>.
/// P2.3: Title is required (≤ 200 chars) and Priority must be a
/// defined <see cref="AssetFlow.Domain.Enums.IssuePriority"/> value.
/// The validator runs first at the wire boundary so the controller
/// returns 400, not 409 or 500.
/// </summary>
/// <remarks>
/// P3.7: there is no <c>ReportedByEmployeeId</c> rule any more — the
/// reporter is derived server-side from the caller's linked Employee
/// row, so it is never a client-supplied value to validate.
/// </remarks>
public class CreateAssetIssueValidator : AbstractValidator<CreateAssetIssueCommand>
{
    public CreateAssetIssueValidator()
    {
        RuleFor(c => c.AssetId)
            .NotEqual(Guid.Empty).WithMessage("AssetId is required.");

        RuleFor(c => c.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(200).WithMessage("Title must be 200 characters or fewer.");

        RuleFor(c => c.Priority)
            .IsInEnum().WithMessage("Priority must be a valid IssuePriority value.");

        RuleFor(c => c.Description)
            .NotEmpty().WithMessage("Description is required.")
            .MinimumLength(5).WithMessage("Description must be at least 5 characters.")
            .MaximumLength(2000).WithMessage("Description must be 2000 characters or fewer.");
    }
}