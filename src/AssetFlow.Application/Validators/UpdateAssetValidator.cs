using AssetFlow.Application.Commands;
using FluentValidation;

namespace AssetFlow.Application.Validators;

/// <summary>
/// Validates <see cref="UpdateAssetCommand"/> before the handler is invoked.
/// Name must be non-empty; CategoryId must be non-empty.
/// </summary>
public class UpdateAssetValidator : AbstractValidator<UpdateAssetCommand>
{
    public UpdateAssetValidator()
    {
        RuleFor(c => c.AssetId)
            .NotEqual(Guid.Empty).WithMessage("AssetId is required.");

        RuleFor(c => c.Name)
            .NotEmpty().WithMessage("Name is required.")
            .MaximumLength(200);

        RuleFor(c => c.CategoryId)
            .NotEqual(Guid.Empty).WithMessage("CategoryId is required.");

        RuleFor(c => c.SerialNumber)
            .MaximumLength(100)
            .When(c => !string.IsNullOrEmpty(c.SerialNumber));

        RuleFor(c => c.Model)
            .MaximumLength(100)
            .When(c => !string.IsNullOrEmpty(c.Model));

        RuleFor(c => c.Notes)
            .MaximumLength(2000)
            .When(c => !string.IsNullOrEmpty(c.Notes));
    }
}