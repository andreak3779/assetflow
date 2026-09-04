using AssetFlow.Application.Commands;
using FluentValidation;

namespace AssetFlow.Application.Validators;

/// <summary>
/// Validates <see cref="UpdateVendorCommand"/>. Same shape as
/// <c>CreateVendorValidator</c> would be (which doesn't exist yet —
/// the create path goes through the entity factory's own checks, with
/// the wire-boundary validation pending; this validator lands the
/// update path's validation only).
/// </summary>
public class UpdateVendorValidator : AbstractValidator<UpdateVendorCommand>
{
    public UpdateVendorValidator()
    {
        RuleFor(c => c.VendorId)
            .NotEqual(Guid.Empty).WithMessage("VendorId is required.");

        RuleFor(c => c.Name)
            .NotEmpty().WithMessage("Vendor name is required.")
            .MaximumLength(200);

        RuleFor(c => c.ContactEmail)
            .NotEmpty().WithMessage("Contact email is required.")
            .EmailAddress().WithMessage("Contact email must be a valid email address.")
            .MaximumLength(256);

        RuleFor(c => c.Phone)
            .MaximumLength(50);
    }
}
