using AssetFlow.Application.Commands;
using AssetFlow.Application.Handlers;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.Exceptions;
using AssetFlow.Tests.Builders;
using AssetFlow.Tests.Fakes;
using FluentAssertions;
using MediatR;

namespace AssetFlow.Tests.Unit.Application;

/// <summary>
/// TDD specs for <see cref="AssignAssetHandler"/>.
/// Pattern: write the tests first, watch them fail (RED), then implement the handler (GREEN).
/// Every failure-path test asserts <c>SaveChangesCallCount == 0</c> — no accidental saves.
/// </summary>
public class AssignAssetHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeDateTimeProvider _clock = new();

    private IRequestHandler<AssignAssetCommand, Guid> CreateHandler() =>
        new AssignAssetHandler(_uow, _clock);

    [Fact]
    public async Task Handle_WhenAssetIsAvailable_ShouldCreateAssignmentAndSaveChanges()
    {
        // Arrange
        var asset = new AssetBuilder().Build();
        await _uow.Assets.AddAsync(asset);

        var command = new AssignAssetCommand(asset.Id, Guid.NewGuid(), "admin-user");

        // Act
        var assignmentId = await CreateHandler().Handle(command, default);

        // Assert
        assignmentId.Should().NotBeEmpty();
        _uow.AssetAssignments.All.Should().HaveCount(1);
        _uow.SaveChangesCallCount.Should().Be(1);
        asset.Status.Should().Be(AssetStatus.Assigned);
    }

    [Fact]
    public async Task Handle_WhenAssetNotFound_ShouldThrowKeyNotFoundExceptionAndNotSave()
    {
        var command = new AssignAssetCommand(Guid.NewGuid(), Guid.NewGuid(), "user");

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*not found*");
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_WhenAssetAlreadyAssigned_ShouldThrowAndNotSave()
    {
        var asset = new AssetBuilder().BuildAssigned();
        await _uow.Assets.AddAsync(asset);

        // Add an existing active assignment for that asset
        var existing = new AssetAssignmentBuilder().ForAsset(asset.Id).Build();
        await _uow.AssetAssignments.AddAsync(existing);

        var command = new AssignAssetCommand(asset.Id, Guid.NewGuid(), "user");

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<AssetAlreadyAssignedException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_WhenAssetUnderMaintenance_ShouldThrowAssetNotAvailableExceptionAndNotSave()
    {
        var asset = new AssetBuilder().Build();
        asset.SendToMaintenance(asset.Id);
        await _uow.Assets.AddAsync(asset);

        var command = new AssignAssetCommand(asset.Id, Guid.NewGuid(), "user");

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<AssetNotAvailableException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }
}