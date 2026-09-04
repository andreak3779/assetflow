using AssetFlow.Application.Commands;
using AssetFlow.Domain.Enums;
using FluentValidation;

namespace AssetFlow.Application.Validators;

/// <summary>
/// P2 close-out: validates <see cref="UpdateMaintenanceCommand"/>.
/// Same shape as <see cref="CreateMaintenanceRecordValidator"/> minus
/// the <c>AssetId</c> check (the route id owns that contract).
/// </summary>
public class UpdateMaintenanceValidator : AbstractValidator<UpdateMaintenanceCommand>
{
    public UpdateMaintenanceValidator()
    {
        RuleFor(c => c.MaintenanceRecordId)
            .NotEqual(Guid.Empty).WithMessage("MaintenanceRecordId is required.");

        RuleFor(c => c.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(200).WithMessage("Title must be 200 characters or fewer.");

        RuleFor(c => c.Description)
            .NotEmpty().WithMessage("Description is required.")
            .MaximumLength(2000).WithMessage("Description must be 2000 characters or fewer.");

        RuleFor(c => c.Type)
            .IsInEnum().WithMessage("Type must be a valid MaintenanceType value.");

        // Same "ScheduledDate not in past" rule as create.
        RuleFor(c => c.ScheduledDate)
            .GreaterThanOrEqualTo(DateOnly.FromDateTime(DateTime.UtcNow))
            .WithMessage("ScheduledDate cannot be in the past.");

        RuleFor(c => c.Cost)
            .GreaterThanOrEqualTo(0)
            .When(c => c.Cost.HasValue)
            .WithMessage("Cost cannot be negative.");

        RuleFor(c => c.VendorId)
            .NotEqual(Guid.Empty)
            .When(c => c.VendorId.HasValue)
            .WithMessage("VendorId cannot be an empty Guid.");
    }
}
