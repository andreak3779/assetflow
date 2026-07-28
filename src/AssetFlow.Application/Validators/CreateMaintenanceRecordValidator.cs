using AssetFlow.Application.Commands;
using FluentValidation;

namespace AssetFlow.Application.Validators;

/// <summary>
/// Validates <see cref="CreateMaintenanceRecordCommand"/>.
/// </summary>
public class CreateMaintenanceRecordValidator : AbstractValidator<CreateMaintenanceRecordCommand>
{
    public CreateMaintenanceRecordValidator()
    {
        RuleFor(c => c.AssetId)
            .NotEqual(Guid.Empty).WithMessage("AssetId is required.");

        RuleFor(c => c.Description)
            .NotEmpty().WithMessage("Description is required.")
            .MaximumLength(2000);

        RuleFor(c => c.PerformedBy)
            .NotEmpty().WithMessage("PerformedBy is required.");
    }
}