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
    }
}