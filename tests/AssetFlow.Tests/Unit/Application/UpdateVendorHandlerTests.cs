using AssetFlow.Application.Commands;
using AssetFlow.Application.Handlers;
using AssetFlow.Tests.Builders;
using AssetFlow.Tests.Fakes;
using FluentAssertions;

namespace AssetFlow.Tests.Unit.Application;

/// <summary>
/// P2 close-out: tests for <see cref="UpdateVendorHandler"/>.
/// Mirrors the create-path coverage but for the update path.
/// </summary>
public class UpdateVendorHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();

    private UpdateVendorHandler CreateHandler() => new(_uow);

    [Fact]
    public async Task Handle_WhenVendorExists_ShouldUpdateAndReturnTrue()
    {
        var existing = new VendorBuilder()
            .WithName("Old Name")
            .WithContactEmail("old@example.com")
            .WithPhone("555-0000")
            .Build();
        await _uow.Vendors.AddAsync(existing);

        var command = new UpdateVendorCommand(
            existing.Id, "New Name", "new@example.com", "555-1111");

        var result = await CreateHandler().Handle(command, default);

        result.Should().BeTrue();
        var reloaded = await _uow.Vendors.GetByIdAsync(existing.Id);
        reloaded!.Name.Should().Be("New Name");
        reloaded.ContactEmail.Should().Be("new@example.com");
        reloaded.Phone.Should().Be("555-1111");
    }

    [Fact]
    public async Task Handle_WhenVendorMissing_ShouldThrowKeyNotFoundException()
    {
        var command = new UpdateVendorCommand(
            Guid.NewGuid(), "Any", "any@example.com", "555-0000");

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*was not found*");
    }

    [Fact]
    public async Task Handle_WithEmptyName_ShouldThrowArgumentException()
    {
        var existing = new VendorBuilder().Build();
        await _uow.Vendors.AddAsync(existing);

        var command = new UpdateVendorCommand(
            existing.Id, "  ", "valid@example.com", "555-0000");

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*name*");
    }

    [Fact]
    public async Task Handle_WithInvalidEmail_ShouldThrowArgumentException()
    {
        var existing = new VendorBuilder().Build();
        await _uow.Vendors.AddAsync(existing);

        var command = new UpdateVendorCommand(
            existing.Id, "Valid Name", "not-an-email", "555-0000");

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*email*");
    }
}
