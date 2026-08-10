using AssetFlow.Application.Queries;
using FluentValidation;

namespace AssetFlow.Application.Validators;

/// <summary>
/// Validates <see cref="GetAssetsQuery"/> before the handler is invoked.
/// PageSize is clamped to [1, 200] — outside that range the validator fails
/// rather than silently truncating, so misconfigured callers see the error.
/// </summary>
public class GetAssetsQueryValidator : AbstractValidator<GetAssetsQuery>
{
    public const int MinPageSize = 1;
    public const int MaxPageSize = 200;
    public const int MinPageNumber = 1;

    public GetAssetsQueryValidator()
    {
        RuleFor(q => q.PageSize)
            .InclusiveBetween(MinPageSize, MaxPageSize)
            .WithMessage($"PageSize must be between {MinPageSize} and {MaxPageSize}.");

        RuleFor(q => q.PageNumber)
            .GreaterThanOrEqualTo(MinPageNumber)
            .WithMessage($"PageNumber must be >= {MinPageNumber}.");
    }
}