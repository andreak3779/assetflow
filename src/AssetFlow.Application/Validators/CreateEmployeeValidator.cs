using AssetFlow.Application.Commands;
using FluentValidation;

namespace AssetFlow.Application.Validators;

/// <summary>
/// Validates <see cref="CreateEmployeeCommand"/> before the handler is invoked.
/// EmployeeNumber must match the EMP-NNNNN format enforced by EmployeeNumber.Create.
/// First name, last name, and email must be non-empty.
/// </summary>
public class CreateEmployeeValidator : AbstractValidator<CreateEmployeeCommand>
{
    public CreateEmployeeValidator()
    {
        RuleFor(c => c.EmployeeNumber)
            .NotEmpty().WithMessage("EmployeeNumber is required.")
            .Matches(@"^EMP-\d{5}$")
                .WithMessage("EmployeeNumber must match the format 'EMP-NNNNN' (e.g. EMP-00001).");

        RuleFor(c => c.FirstName)
            .NotEmpty().WithMessage("First name is required.")
            .MaximumLength(100);

        RuleFor(c => c.LastName)
            .NotEmpty().WithMessage("Last name is required.")
            .MaximumLength(100);

        RuleFor(c => c.Email)
            .NotEmpty().WithMessage("Email is required.")
            .MaximumLength(256);

        // P2.2: optional org-structure FKs. Validate that if a caller
        // supplies an FK, it isn't Guid.Empty — Guid.Empty on an optional
        // FK is a smell (someone passed an uninitialised value through
        // the binding layer). Self-management rejection (ManagerId ==
        // Id) is enforced in the domain factory; the validator can't
        // compare them because CreateEmployeeCommand doesn't carry Id.
        When(c => c.DepartmentId.HasValue, () =>
        {
            RuleFor(c => c.DepartmentId!.Value)
                .NotEqual(Guid.Empty)
                .WithMessage("DepartmentId, if supplied, must not be Guid.Empty.");
        });

        When(c => c.ManagerId.HasValue, () =>
        {
            RuleFor(c => c.ManagerId!.Value)
                .NotEqual(Guid.Empty)
                .WithMessage("ManagerId, if supplied, must not be Guid.Empty.");
        });
    }
}