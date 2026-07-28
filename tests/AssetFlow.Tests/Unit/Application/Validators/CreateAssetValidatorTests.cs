using AssetFlow.Application.Commands;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Validators;
using FluentAssertions;
using FluentValidation.TestHelper;

namespace AssetFlow.Tests.Unit.Application.Validators;

public class CreateAssetValidatorTests
{
    private readonly CreateAssetValidator _validator = new();

    private static CreateAssetDto ValidDto() => new(
        Tag: "AST-00001",
        Name: "Laptop",
        CategoryId: Guid.NewGuid(),
        VendorId: null,
        SerialNumber: null,
        Model: null,
        PurchaseDate: null,
        WarrantyExpiresAt: null,
        Notes: null);

    [Fact]
    public void Validate_WithValidCommand_ShouldPass()
    {
        var cmd = new CreateAssetCommand(ValidDto(), "user-1");
        var result = _validator.TestValidate(cmd);
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WithEmptyOrWhitespaceName_ShouldFailWithMessage(string name)
    {
        var dto = ValidDto() with { Name = name };
        var cmd = new CreateAssetCommand(dto, "user-1");
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.Dto.Name);
    }

    [Theory]
    [InlineData("BADTAG")]
    [InlineData("ast-00001")]
    [InlineData("AST-1")]
    [InlineData("AST-123456")]
    public void Validate_WithInvalidTagFormat_ShouldFailWithMessage(string tag)
    {
        var dto = ValidDto() with { Tag = tag };
        var cmd = new CreateAssetCommand(dto, "user-1");
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.Dto.Tag);
    }

    [Fact]
    public void Validate_WithEmptyCategoryId_ShouldFail()
    {
        var dto = ValidDto() with { CategoryId = Guid.Empty };
        var cmd = new CreateAssetCommand(dto, "user-1");
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.Dto.CategoryId);
    }

    [Fact]
    public void Validate_WithEmptyCreatedByUserId_ShouldFail()
    {
        var cmd = new CreateAssetCommand(ValidDto(), " ");
        var result = _validator.TestValidate(cmd);
        result.ShouldHaveValidationErrorFor(c => c.CreatedByUserId);
    }
}