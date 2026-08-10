using AssetFlow.Application.Queries;
using FluentValidation;

namespace AssetFlow.Application.Validators;

/// <summary>
/// Validates <see cref="GetIssuesQuery"/> before the handler is invoked.
/// Same page-size contract as <see cref="GetAssetsQueryValidator"/>.
/// </summary>
public class GetIssuesQueryValidator : AbstractValidator<GetIssuesQuery>
{
    public GetIssuesQueryValidator()
    {
        RuleFor(q => q.PageSize)
            .InclusiveBetween(GetAssetsQueryValidator.MinPageSize, GetAssetsQueryValidator.MaxPageSize)
            .WithMessage($"PageSize must be between {GetAssetsQueryValidator.MinPageSize} and {GetAssetsQueryValidator.MaxPageSize}.");

        RuleFor(q => q.PageNumber)
            .GreaterThanOrEqualTo(GetAssetsQueryValidator.MinPageNumber)
            .WithMessage($"PageNumber must be >= {GetAssetsQueryValidator.MinPageNumber}.");
    }
}