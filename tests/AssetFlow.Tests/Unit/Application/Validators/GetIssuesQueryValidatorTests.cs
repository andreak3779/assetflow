using AssetFlow.Application.Queries;
using AssetFlow.Application.Validators;
using AssetFlow.Domain.Enums;
using FluentAssertions;
using FluentValidation.TestHelper;

namespace AssetFlow.Tests.Unit.Application.Validators;

/// <summary>
/// TDD specs for <see cref="GetIssuesQueryValidator"/>.
/// </summary>
public class GetIssuesQueryValidatorTests
{
    private readonly GetIssuesQueryValidator _validator = new();

    private static GetIssuesQuery ValidQuery() =>
        new(Status: null, AssetId: null, PageNumber: 1, PageSize: 10);

    [Fact]
    public void Validate_WithValidQuery_ShouldNotHaveAnyErrors()
    {
        var result = _validator.TestValidate(ValidQuery());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_WithPageSizeZero_ShouldFail()
    {
        var result = _validator.TestValidate(ValidQuery() with { PageSize = 0 });

        result.ShouldHaveValidationErrorFor(q => q.PageSize);
    }

    [Fact]
    public void Validate_WithPageSizeOver200_ShouldFail()
    {
        var result = _validator.TestValidate(ValidQuery() with { PageSize = 201 });

        result.ShouldHaveValidationErrorFor(q => q.PageSize);
    }

    [Fact]
    public void Validate_WithFilters_ShouldAcceptThem()
    {
        var result = _validator.TestValidate(ValidQuery() with
        {
            Status = AssetIssueStatus.Open,
            AssetId = Guid.NewGuid()
        });

        result.ShouldNotHaveAnyValidationErrors();
    }
}