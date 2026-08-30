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
///
/// P1.5: handler resolves the operator user id from
/// <see cref="FakeUserContext"/> (defaulting to <c>"user-1"</c>, Admin)
/// rather than the command body.
/// </summary>
public class ReturnAssetHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeDateTimeProvider _clock = new();
    private readonly FakeUserContext _user = new();

    private IRequestHandler<ReturnAssetCommand, Guid> CreateHandler() =>
        new ReturnAssetHandler(_uow, _clock, _user);

    [Fact]
    public async Task Handle_WhenActiveAssignmentExists_ShouldCloseAssignmentAndSetAssetAvailable()
    {
        // Arrange
        var asset = new AssetBuilder().BuildAssigned();
        await _uow.Assets.AddAsync(asset);

        var assignment = new AssetAssignmentBuilder().ForAsset(asset.Id).Build();
        await _uow.AssetAssignments.AddAsync(assignment);

        var command = new ReturnAssetCommand(asset.Id);

        // Act
        await CreateHandler().Handle(command, default);

        // Assert
        assignment.IsActive.Should().BeFalse();
        assignment.ReturnedByUserId.Should().Be(FakeUserContext.DefaultUserId);
        assignment.ReturnedAt.Should().NotBeNull();
        asset.Status.Should().Be(AssetStatus.Available);
        _uow.SaveChangesCallCount.Should().Be(1);

        // Regression for bug #1 stronger fix: returning the asset must also
        // clear AssignedToEmployeeId on the entity so the state machine is
        // internally consistent.
        asset.AssignedToEmployeeId.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WhenAssetNotFound_ShouldThrowKeyNotFoundExceptionAndNotSave()
    {
        var command = new ReturnAssetCommand(Guid.NewGuid());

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

        var command = new ReturnAssetCommand(asset.Id);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<AssetNotAvailableException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_WhenAssignmentAlreadyClosed_ShouldThrowAssetNotAvailableExceptionAndNotSave()
    {
        // Asset is still Assigned in domain (since AssetAssignment.Return only
        // marks the assignment closed, not the asset), but the only assignment
        // is already closed. The handler queries for an *active* assignment and
        // bails when none is found — it does not call AssetAssignment.Return on
        // the closed row, so we never reach the AssignmentAlreadyReturnedException
        // path here. The exception type at the handler boundary is
        // AssetNotAvailableException ("no active assignment to close").
        // The AssignmentAlreadyReturnedException itself is covered by the
        // AssetAssignmentTests domain test.
        var asset = new AssetBuilder().BuildAssigned();
        await _uow.Assets.AddAsync(asset);

        var closed = new AssetAssignmentBuilder().ForAsset(asset.Id).BuildClosed();
        await _uow.AssetAssignments.AddAsync(closed);

        var command = new ReturnAssetCommand(asset.Id);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<AssetNotAvailableException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }
}