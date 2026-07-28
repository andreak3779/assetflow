using AssetFlow.Application.Commands;
using FluentValidation;

namespace AssetFlow.Application.Validators;

/// <summary>
/// Validates <see cref="AssignAssetCommand"/>.
/// </summary>
public class AssignAssetValidator : AbstractValidator<AssignAssetCommand>
{
    public AssignAssetValidator()
    {
        RuleFor(c => c.AssetId)
            .NotEqual(Guid.Empty).WithMessage("AssetId is required.");

        RuleFor(c => c.EmployeeId)
            .NotEqual(Guid.Empty).WithMessage("EmployeeId is required.");

        RuleFor(c => c.AssignedByUserId)
            .NotEmpty().WithMessage("AssignedByUserId is required.");
    }
}