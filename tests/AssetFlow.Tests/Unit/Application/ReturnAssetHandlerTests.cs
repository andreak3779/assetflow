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
/// TDD specs for <see cref="ReturnAssetHandler"/>.
/// </summary>
public class ReturnAssetHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeDateTimeProvider _clock = new();

    private IRequestHandler<ReturnAssetCommand, Guid> CreateHandler() =>
        new ReturnAssetHandler(_uow, _clock);

    [Fact]
    public async Task Handle_WhenActiveAssignmentExists_ShouldCloseAssignmentAndSetAssetAvailable()
    {
        // Arrange
        var asset = new AssetBuilder().BuildAssigned();
        await _uow.Assets.AddAsync(asset);

        var assignment = new AssetAssignmentBuilder().ForAsset(asset.Id).Build();
        await _uow.AssetAssignments.AddAsync(assignment);

        var command = new ReturnAssetCommand(asset.Id, "returning-user");

        // Act
        await CreateHandler().Handle(command, default);

        // Assert
        assignment.IsActive.Should().BeFalse();
        assignment.ReturnedByUserId.Should().Be("returning-user");
        assignment.ReturnedAt.Should().NotBeNull();
        asset.Status.Should().Be(AssetStatus.Available);
        _uow.SaveChangesCallCount.Should().Be(1);
    }

    [Fact]
    public async Task Handle_WhenAssetNotFound_ShouldThrowKeyNotFoundExceptionAndNotSave()
    {
        var command = new ReturnAssetCommand(Guid.NewGuid(), "user");

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<KeyNotFoundException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_WhenNoActiveAssignment_ShouldThrowAssetNotAvailableExceptionAndNotSave()
    {
        // Asset is Available (no assignment) — nothing to return.
        var asset = new AssetBuilder().Build();
        await _uow.Assets.AddAsync(asset);

        var command = new ReturnAssetCommand(asset.Id, "user");

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<AssetNotAvailableException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_WhenAssignmentAlreadyReturned_ShouldThrowAssetNotAvailableExceptionAndNotSave()
    {
        // Asset is still Assigned in domain (since AssetAssignment.Return just marks the assignment
        // closed, not the asset), but the active assignment is gone — handler should treat this
        // as "no active assignment" and throw AssetNotAvailableException, not save anything.
        var asset = new AssetBuilder().BuildAssigned();
        await _uow.Assets.AddAsync(asset);

        var closed = new AssetAssignmentBuilder().ForAsset(asset.Id).BuildClosed();
        await _uow.AssetAssignments.AddAsync(closed);

        var command = new ReturnAssetCommand(asset.Id, "user");

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<AssetNotAvailableException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }
}