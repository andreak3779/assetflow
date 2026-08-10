using AssetFlow.Application.Queries;
using AssetFlow.Application.Validators;
using AssetFlow.Domain.Enums;
using FluentAssertions;
using FluentValidation.TestHelper;

namespace AssetFlow.Tests.Unit.Application.Validators;

/// <summary>
/// TDD specs for <see cref="GetAssetsQueryValidator"/>.
/// </summary>
public class GetAssetsQueryValidatorTests
{
    private readonly GetAssetsQueryValidator _validator = new();

    private static GetAssetsQuery ValidQuery() =>
        new(Status: null, CategoryId: null, PageNumber: 1, PageSize: 10);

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
    public void Validate_WithPageNumberZero_ShouldFail()
    {
        var result = _validator.TestValidate(ValidQuery() with { PageNumber = 0 });

        result.ShouldHaveValidationErrorFor(q => q.PageNumber);
    }

    [Fact]
    public void Validate_WithPageSizeAtBoundary_ShouldNotFail()
    {
        // Both the lower (1) and upper (200) bounds must be inclusive.
        _validator.TestValidate(ValidQuery() with { PageSize = 1 }).IsValid.Should().BeTrue();
        _validator.TestValidate(ValidQuery() with { PageSize = 200 }).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithFilters_ShouldAcceptThem()
    {
        var result = _validator.TestValidate(ValidQuery() with
        {
            Status = AssetStatus.Assigned,
            CategoryId = Guid.NewGuid()
        });

        result.ShouldNotHaveAnyValidationErrors();
    }
}