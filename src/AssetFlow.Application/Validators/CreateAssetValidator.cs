using AssetFlow.Application.Commands;
using FluentValidation;

namespace AssetFlow.Application.Validators;

/// <summary>
/// Validates <see cref="CreateAssetCommand"/> before the handler is invoked.
/// Tag must match the AST-NNNNN format enforced by <c>AssetTag.Create</c>.
/// Name must be non-empty. Category id must be non-empty.
/// </summary>
public class CreateAssetValidator : AbstractValidator<CreateAssetCommand>
{
    public CreateAssetValidator()
    {
        RuleFor(c => c.Dto.Tag)
            .NotEmpty().WithMessage("Tag is required.")
            .Matches(@"^AST-\d{5}$")
                .WithMessage("Tag must match the format 'AST-NNNNN' (e.g. AST-00001).");

        RuleFor(c => c.Dto.Name)
            .NotEmpty().WithMessage("Name is required.")
            .MaximumLength(200);

        RuleFor(c => c.Dto.CategoryId)
            .NotEqual(Guid.Empty).WithMessage("CategoryId is required.");

        // P1.5: CreatedByUserId removed from the command — the operator's
        // user id now comes from IUserContext (resolved by the handler).
        // The [Authorize] attribute on the controller guarantees an
        // authenticated principal, so the handler's RequireUserId() will
        // not throw at request time.
    }
}