using AssetFlow.Application.Commands;
using AssetFlow.Domain.Enums;
using FluentValidation;

namespace AssetFlow.Application.Validators;

/// <summary>
/// Validates <see cref="CreateMaintenanceRecordCommand"/>.
/// P2.4 additions:
///   - <c>Title</c> required, ≤ 200 chars (matches entity + configuration).
///   - <c>Type</c> must be a defined <see cref="MaintenanceType"/> value.
///   - <c>ScheduledDate</c> must not be in the past — explicitly called
///     out in the status doc as the P2.4 deliverable.
///   - <c>Cost</c> if present must be ≥ 0 (negative costs are a data
///     entry error).
/// </summary>
public class CreateMaintenanceRecordValidator : AbstractValidator<CreateMaintenanceRecordCommand>
{
    public CreateMaintenanceRecordValidator()
    {
        RuleFor(c => c.AssetId)
            .NotEqual(Guid.Empty).WithMessage("AssetId is required.");

        RuleFor(c => c.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(200).WithMessage("Title must be 200 characters or fewer.");

        RuleFor(c => c.Description)
            .NotEmpty().WithMessage("Description is required.")
            .MaximumLength(2000).WithMessage("Description must be 2000 characters or fewer.");

        RuleFor(c => c.Type)
            .IsInEnum().WithMessage("Type must be a valid MaintenanceType value.");

        // P2.4 explicit deliverable: ScheduledDate not in past.
        // We can't inject the clock here without plumbing (FluentValidation
        // doesn't compose with DI by default), so the rule checks against
        // DateOnly.FromDateTime(DateTime.UtcNow). Acceptable for a wire
        // boundary check; the entity itself doesn't enforce this rule
        // because it's a business rule (scheduled-for-future) rather
        // than a structural invariant.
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