using AssetFlow.Application.Commands;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Handlers;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.Exceptions;
using AssetFlow.Tests.Builders;
using AssetFlow.Tests.Fakes;
using FluentAssertions;
using MediatR;

namespace AssetFlow.Tests.Unit.Application;

/// <summary>
/// TDD specs for <see cref="CreateAssetHandler"/>.
/// </summary>
public class CreateAssetHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();

    private IRequestHandler<CreateAssetCommand, Guid> CreateHandler() =>
        new CreateAssetHandler(_uow);

    [Fact]
    public async Task Handle_WithUniqueTag_ShouldAddAssetAndReturnNewId()
    {
        var dto = new CreateAssetDto(
            Tag: "AST-00010",
            Name: "New Laptop",
            CategoryId: Guid.NewGuid(),
            VendorId: null,
            SerialNumber: null,
            Model: null,
            Description: null,
            PurchaseDate: null,
            PurchaseCost: null,
            WarrantyExpiry: null,
            Notes: null);
        var command = new CreateAssetCommand(dto);

        var id = await CreateHandler().Handle(command, default);

        id.Should().NotBeEmpty();
        _uow.Assets.All.Should().HaveCount(1);
        _uow.Assets.All.Single().Name.Should().Be("New Laptop");
        _uow.Assets.All.Single().Status.Should().Be(AssetStatus.Available);
        _uow.SaveChangesCallCount.Should().Be(1);
    }

    [Fact]
    public async Task Handle_WithDuplicateTag_ShouldThrowDuplicateAssetTagExceptionAndNotSave()
    {
        // Bug-follow-up: the handler used to throw InvalidOperationException,
        // which the global exception middleware would have mapped to 500.
        // DuplicateAssetTagException derives from DomainException and maps
        // to 409 Conflict — the correct client error.
        var existingAsset = new AssetBuilder().WithTag("AST-00010").Build();
        await _uow.Assets.AddAsync(existingAsset);

        var dto = new CreateAssetDto(
            Tag: "AST-00010",
            Name: "Another Laptop",
            CategoryId: Guid.NewGuid(),
            VendorId: null,
            SerialNumber: null,
            Model: null,
            Description: null,
            PurchaseDate: null,
            PurchaseCost: null,
            WarrantyExpiry: null,
            Notes: null);
        var command = new CreateAssetCommand(dto);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<DuplicateAssetTagException>()
            .WithMessage("*already in use*");
        _uow.SaveChangesCallCount.Should().Be(0);
        _uow.Assets.All.Should().HaveCount(1); // only the existing one
    }

    [Fact]
    public async Task Handle_WithInvalidTagFormat_ShouldThrowFromDomainAndNotSave()
    {
        // Domain AssetTag.Create validates format — invalid tags throw ArgumentException
        // before reaching the repository.
        var dto = new CreateAssetDto(
            Tag: "BADTAG",
            Name: "Laptop",
            CategoryId: Guid.NewGuid(),
            VendorId: null,
            SerialNumber: null,
            Model: null,
            Description: null,
            PurchaseDate: null,
            PurchaseCost: null,
            WarrantyExpiry: null,
            Notes: null);
        var command = new CreateAssetCommand(dto);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<ArgumentException>();
        _uow.SaveChangesCallCount.Should().Be(0);
        _uow.Assets.All.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WithDescriptiveFields_ShouldPopulateThemOnAsset()
    {
        // Arrange
        var categoryId = Guid.NewGuid();
        var vendorId = Guid.NewGuid();
        var purchaseDate = DateTimeOffset.UtcNow.AddYears(-1);
        var warranty = new DateOnly(DateTime.UtcNow.Year + 2, 1, 15);
        var dto = new CreateAssetDto(
            Tag: "AST-00020",
            Name: "Dell Latitude",
            CategoryId: categoryId,
            VendorId: vendorId,
            SerialNumber: "SN-DEL-12345",
            Model: "Latitude 5540",
            Description: "Engineering laptop",
            PurchaseDate: purchaseDate,
            PurchaseCost: 1450.00m,
            WarrantyExpiry: warranty,
            Notes: "Refurb unit");
        var command = new CreateAssetCommand(dto);

        // Act
        await CreateHandler().Handle(command, default);

        // Assert
        var saved = _uow.Assets.All.Single();
        saved.CategoryId.Should().Be(categoryId);
        saved.VendorId.Should().Be(vendorId);
        saved.SerialNumber.Should().Be("SN-DEL-12345");
        saved.Model.Should().Be("Latitude 5540");
        saved.Description.Should().Be("Engineering laptop");
        saved.PurchaseDate.Should().Be(purchaseDate);
        saved.PurchaseCost.Should().Be(1450.00m);
        saved.WarrantyExpiry.Should().Be(warranty);
        saved.Notes.Should().Be("Refurb unit");
    }

    [Fact]
    public async Task Handle_WithEmptyCategoryId_ShouldThrowArgumentExceptionAndNotSave()
    {
        var dto = new CreateAssetDto(
            Tag: "AST-00021",
            Name: "No-Category Laptop",
            CategoryId: Guid.Empty,
            VendorId: null,
            SerialNumber: null,
            Model: null,
            Description: null,
            PurchaseDate: null,
            PurchaseCost: null,
            WarrantyExpiry: null,
            Notes: null);
        var command = new CreateAssetCommand(dto);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<ArgumentException>();
        _uow.SaveChangesCallCount.Should().Be(0);
        _uow.Assets.All.Should().BeEmpty();
    }

    // Note: Name validation (empty/whitespace) is enforced by the FluentValidation
    // CreateAssetValidator in Phase 2.E, not by the domain Asset factory.
}