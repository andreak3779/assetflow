using AssetFlow.Application.Queries;
using AssetFlow.Application.Validators;
using FluentAssertions;
using FluentValidation.TestHelper;

namespace AssetFlow.Tests.Unit.Application.Validators;

public class GetWarrantyExpiringReportValidatorTests
{
    private readonly GetWarrantyExpiringReportValidator _validator = new();

    [Theory]
    [InlineData(1)]
    [InlineData(30)]
    [InlineData(365)]
    public void Validate_WithinRange_ShouldPass(int withinDays)
    {
        var result = _validator.TestValidate(new GetWarrantyExpiringReportQuery(withinDays));
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(366)]
    [InlineData(10000)]
    public void Validate_OutOfRange_ShouldFail(int withinDays)
    {
        var result = _validator.TestValidate(new GetWarrantyExpiringReportQuery(withinDays));
        result.ShouldHaveValidationErrorFor(q => q.WithinDays);
    }

    [Fact]
    public void Validate_Default30_ShouldPass()
    {
        // The query's default is 30 — must be in the accepted range.
        var result = _validator.TestValidate(new GetWarrantyExpiringReportQuery());
        result.IsValid.Should().BeTrue();
    }
}
