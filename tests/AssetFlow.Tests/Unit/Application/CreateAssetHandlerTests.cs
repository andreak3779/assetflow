using AssetFlow.Application.Commands;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Handlers;
using AssetFlow.Domain.Enums;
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
            PurchaseDate: null,
            WarrantyExpiresAt: null,
            Notes: null);
        var command = new CreateAssetCommand(dto, "user-1");

        var id = await CreateHandler().Handle(command, default);

        id.Should().NotBeEmpty();
        _uow.Assets.All.Should().HaveCount(1);
        _uow.Assets.All.Single().Name.Should().Be("New Laptop");
        _uow.Assets.All.Single().Status.Should().Be(AssetStatus.Available);
        _uow.SaveChangesCallCount.Should().Be(1);
    }

    [Fact]
    public async Task Handle_WithDuplicateTag_ShouldThrowAndNotSave()
    {
        var existingAsset = new AssetBuilder().WithTag("AST-00010").Build();
        await _uow.Assets.AddAsync(existingAsset);

        var dto = new CreateAssetDto(
            Tag: "AST-00010",
            Name: "Another Laptop",
            CategoryId: Guid.NewGuid(),
            VendorId: null,
            SerialNumber: null,
            Model: null,
            PurchaseDate: null,
            WarrantyExpiresAt: null,
            Notes: null);
        var command = new CreateAssetCommand(dto, "user-1");

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<InvalidOperationException>()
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
            PurchaseDate: null,
            WarrantyExpiresAt: null,
            Notes: null);
        var command = new CreateAssetCommand(dto, "user-1");

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<ArgumentException>();
        _uow.SaveChangesCallCount.Should().Be(0);
        _uow.Assets.All.Should().BeEmpty();
    }

    // Note: Name validation (empty/whitespace) is enforced by the FluentValidation
    // CreateAssetValidator in Phase 2.E, not by the domain Asset factory.
}