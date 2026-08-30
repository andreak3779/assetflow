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
///
/// P1.5: handler now resolves the operator user id from
/// <see cref="FakeUserContext"/> (defaulting to <c>"user-1"</c>, Admin)
/// rather than the command body.
/// </summary>
public class AssignAssetHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeDateTimeProvider _clock = new();
    private readonly FakeUserContext _user = new();

    private IRequestHandler<AssignAssetCommand, Guid> CreateHandler() =>
        new AssignAssetHandler(_uow, _clock, _user);

    [Fact]
    public async Task Handle_WhenAssetIsAvailable_ShouldCreateAssignmentAndSaveChanges()
    {
        // Arrange
        var asset = new AssetBuilder().Build();
        await _uow.Assets.AddAsync(asset);

        var command = new AssignAssetCommand(asset.Id, Guid.NewGuid());

        // Act
        var assignmentId = await CreateHandler().Handle(command, default);

        // Assert
        assignmentId.Should().NotBeEmpty();
        _uow.AssetAssignments.All.Should().HaveCount(1);
        _uow.SaveChangesCallCount.Should().Be(1);
        asset.Status.Should().Be(AssetStatus.Assigned);

        // Regression: the handler must persist the EmployeeId from the command
        // (bug #1). The previous implementation passed asset.Id to AssignTo,
        // and the parameter was silently ignored by the entity, so this
        // assertion would have caught it. Asset.AssignTo now also records
        // AssignedToEmployeeId on the entity itself, so we check both.
        var savedAssignment = _uow.AssetAssignments.All.Single();
        savedAssignment.EmployeeId.Should().Be(command.EmployeeId);
        asset.AssignedToEmployeeId.Should().Be(command.EmployeeId);

        // P1.5: the operator user id comes from IUserContext, not the command.
        savedAssignment.AssignedByUserId.Should().Be(FakeUserContext.DefaultUserId);
    }

    [Fact]
    public async Task Handle_WhenAssetNotFound_ShouldThrowKeyNotFoundExceptionAndNotSave()
    {
        var command = new AssignAssetCommand(Guid.NewGuid(), Guid.NewGuid());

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

        var command = new AssignAssetCommand(asset.Id, Guid.NewGuid());

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<AssetAlreadyAssignedException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_WhenAssetUnderMaintenance_ShouldThrowAssetNotAvailableExceptionAndNotSave()
    {
        var asset = new AssetBuilder().Build();
        asset.SendToMaintenance();
        await _uow.Assets.AddAsync(asset);

        var command = new AssignAssetCommand(asset.Id, Guid.NewGuid());

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<AssetNotAvailableException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_WhenAnonymous_ShouldThrowUnauthorizedAccessExceptionAndNotSave()
    {
        // P1.5 hard requirement: handlers that stamp an entity with the
        // operator's user id must run after [Authorize] populated the
        // principal. FakeUserContext with no user id simulates the bug
        // shape (e.g. an [Authorize] attribute accidentally removed).
        _user.UserId = null;
        var asset = new AssetBuilder().Build();
        await _uow.Assets.AddAsync(asset);
        var command = new AssignAssetCommand(asset.Id, Guid.NewGuid());

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }
}