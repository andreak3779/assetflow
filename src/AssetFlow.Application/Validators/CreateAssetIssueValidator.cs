using AssetFlow.Application.Commands;
using FluentValidation;

namespace AssetFlow.Application.Validators;

/// <summary>
/// Validates <see cref="CreateAssetIssueCommand"/>.
/// P2.3: Title is required (≤ 200 chars), Priority must be a defined
/// <see cref="AssetFlow.Domain.Enums.IssuePriority"/> value, and
/// ReportedByEmployeeId must be a non-empty Guid (the entity enforces
/// the same rules defensively — validator runs first at the wire
/// boundary so the controller returns 400, not 409 or 500).
/// </summary>
public class CreateAssetIssueValidator : AbstractValidator<CreateAssetIssueCommand>
{
    public CreateAssetIssueValidator()
    {
        RuleFor(c => c.AssetId)
            .NotEqual(Guid.Empty).WithMessage("AssetId is required.");

        RuleFor(c => c.ReportedByEmployeeId)
            .NotEqual(Guid.Empty).WithMessage("ReportedByEmployeeId is required.");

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