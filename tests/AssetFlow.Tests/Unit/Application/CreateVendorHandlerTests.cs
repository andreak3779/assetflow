using AssetFlow.Application.Commands;
using AssetFlow.Application.Handlers;
using AssetFlow.Tests.Builders;
using AssetFlow.Tests.Fakes;
using FluentAssertions;
using MediatR;

namespace AssetFlow.Tests.Unit.Application;

/// <summary>
/// TDD specs for <see cref="CreateVendorHandler"/>.
/// </summary>
public class CreateVendorHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();

    private IRequestHandler<CreateVendorCommand, Guid> CreateHandler() =>
        new CreateVendorHandler(_uow);

    [Fact]
    public async Task Handle_WithValidData_ShouldAddVendorAndReturnNewId()
    {
        var command = new CreateVendorCommand(
            Name: "Dell Technologies",
            ContactEmail: "sales@dell.example.com",
            Phone: "+1-800-DELL-123");

        var id = await CreateHandler().Handle(command, default);

        id.Should().NotBeEmpty();
        _uow.Vendors.All.Should().HaveCount(1);
        _uow.Vendors.All.Single().Name.Should().Be("Dell Technologies");
        _uow.SaveChangesCallCount.Should().Be(1);
    }

    [Fact]
    public async Task Handle_WithInvalidEmail_ShouldThrowArgumentExceptionAndNotSave()
    {
        // Domain Vendor.Create validates email format.
        var command = new CreateVendorCommand(
            Name: "Acme",
            ContactEmail: "not-an-email",
            Phone: "555-1234");

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<ArgumentException>();
        _uow.SaveChangesCallCount.Should().Be(0);
        _uow.Vendors.All.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WithEmptyName_ShouldThrowArgumentExceptionAndNotSave()
    {
        var command = new CreateVendorCommand(
            Name: "  ",
            ContactEmail: "ok@example.com",
            Phone: "555-1234");

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<ArgumentException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }
}