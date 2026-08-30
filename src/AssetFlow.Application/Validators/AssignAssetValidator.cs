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

        // P1.5: AssignedByUserId removed — resolved by the handler from
        // IUserContext after [Authorize] has populated the principal.
    }
}