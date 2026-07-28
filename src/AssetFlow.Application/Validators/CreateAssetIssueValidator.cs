using AssetFlow.Application.Commands;
using FluentValidation;

namespace AssetFlow.Application.Validators;

/// <summary>
/// Validates <see cref="CreateAssetIssueCommand"/>.
/// Description must be 5-2000 characters.
/// </summary>
public class CreateAssetIssueValidator : AbstractValidator<CreateAssetIssueCommand>
{
    public CreateAssetIssueValidator()
    {
        RuleFor(c => c.AssetId)
            .NotEqual(Guid.Empty).WithMessage("AssetId is required.");

        RuleFor(c => c.ReportedBy)
            .NotEmpty().WithMessage("ReportedBy is required.");

        RuleFor(c => c.Description)
            .NotEmpty().WithMessage("Description is required.")
            .MinimumLength(5).WithMessage("Description must be at least 5 characters.")
            .MaximumLength(2000).WithMessage("Description must be 2000 characters or fewer.");
    }
}