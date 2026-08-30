using AssetFlow.Application.Commands;
using AssetFlow.Application.Validators;
using FluentAssertions;
using FluentValidation.TestHelper;

namespace AssetFlow.Tests.Unit.Application.Validators;

/// <summary>
/// TDD specs for <see cref="UpdateAssetValidator"/>.
/// </summary>
public class UpdateAssetValidatorTests
{
    private readonly UpdateAssetValidator _validator = new();

    private static UpdateAssetCommand ValidCommand() => new(
        AssetId: Guid.NewGuid(),
        Name: "Laptop",
        VendorId: Guid.NewGuid(),
        CategoryId: Guid.NewGuid(),
        SerialNumber: null, Model: null,
        Description: null,
        PurchaseDate: null, PurchaseCost: null,
        WarrantyExpiry: null, Notes: null);

    [Fact]
    public void Validate_WithValidCommand_ShouldNotHaveAnyErrors()
    {
        var result = _validator.TestValidate(ValidCommand());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_WithEmptyAssetId_ShouldFail()
    {
        var result = _validator.TestValidate(ValidCommand() with { AssetId = Guid.Empty });

        result.ShouldHaveValidationErrorFor(c => c.AssetId);
    }

    [Fact]
    public void Validate_WithEmptyCategoryId_ShouldFail()
    {
        var result = _validator.TestValidate(ValidCommand() with { CategoryId = Guid.Empty });

        result.ShouldHaveValidationErrorFor(c => c.CategoryId);
    }

    [Fact]
    public void Validate_WithBlankName_ShouldFail()
    {
        var result = _validator.TestValidate(ValidCommand() with { Name = " " });

        result.ShouldHaveValidationErrorFor(c => c.Name);
    }

    [Fact]
    public void Validate_WithOversizedNotes_ShouldFail()
    {
        var result = _validator.TestValidate(ValidCommand() with { Notes = new string('x', 2001) });

        result.ShouldHaveValidationErrorFor(c => c.Notes);
    }
}