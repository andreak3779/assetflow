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
/// TDD specs for <see cref="CreateMaintenanceRecordHandler"/>.
/// Creating a maintenance record also flips the asset into
/// <c>UnderMaintenance</c> so it cannot be assigned. P2.4: the
/// logged-by user id is resolved from <see cref="AssetFlow.Application.Abstractions.IUserContext"/>
/// (same pattern as AssetAssignment/AssetIssue auditing).
/// </summary>
public class CreateMaintenanceRecordHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeDateTimeProvider _clock = new();
    private readonly FakeUserContext _userContext = new();

    private IRequestHandler<CreateMaintenanceRecordCommand, Guid> CreateHandler() =>
        new CreateMaintenanceRecordHandler(_uow, _clock, _userContext);

    private static CreateMaintenanceRecordCommand ValidCommand(
        Guid assetId, Guid? vendorId = null) =>
        new(
            AssetId: assetId,
            Title: "Replace battery",
            Description: "Battery no longer holds charge.",
            Type: MaintenanceType.Repair,
            ScheduledDate: DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7),
            Cost: 250.00m,
            VendorId: vendorId,
            Notes: "Use OEM parts.");

    [Fact]
    public async Task Handle_WhenAssetIsAvailable_ShouldCreateRecordAndSetAssetUnderMaintenance()
    {
        var asset = new AssetBuilder().Build();
        await _uow.Assets.AddAsync(asset);

        var command = ValidCommand(asset.Id);

        var id = await CreateHandler().Handle(command, default);

        id.Should().NotBeEmpty();
        _uow.MaintenanceRecords.All.Should().HaveCount(1);
        _uow.SaveChangesCallCount.Should().Be(1);
        asset.Status.Should().Be(AssetStatus.UnderMaintenance);

        var record = _uow.MaintenanceRecords.All.Single();
        record.Title.Should().Be("Replace battery");
        record.Description.Should().Be("Battery no longer holds charge.");
        record.Type.Should().Be(MaintenanceType.Repair);
        record.ScheduledDate.Should().Be(command.ScheduledDate);
        record.Cost.Should().Be(250.00m);
        record.VendorId.Should().BeNull();
        record.Notes.Should().Be("Use OEM parts.");
        // P2.4 audit trail — LoggedByUserId is stamped from IUserContext.
        record.LoggedByUserId.Should().Be(FakeUserContext.DefaultUserId);
    }

    [Fact]
    public async Task Handle_WhenAssetNotFound_ShouldThrowKeyNotFoundExceptionAndNotSave()
    {
        var command = ValidCommand(Guid.NewGuid());

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<KeyNotFoundException>();
        _uow.SaveChangesCallCount.Should().Be(0);
        _uow.MaintenanceRecords.All.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WhenAssetAlreadyUnderMaintenance_ShouldThrowAssetNotAvailableExceptionAndNotSave()
    {
        var asset = new AssetBuilder().Build();
        asset.SendToMaintenance();
        await _uow.Assets.AddAsync(asset);

        var command = ValidCommand(asset.Id);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<AssetNotAvailableException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_WhenAssetAlreadyRetired_ShouldThrowInvalidStatusTransitionExceptionAndNotSave()
    {
        // Retired is a terminal state — you cannot send a Retired asset to maintenance.
        var asset = new AssetBuilder().BuildRetired();
        await _uow.Assets.AddAsync(asset);

        var command = ValidCommand(asset.Id);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<InvalidStatusTransitionException>();
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_WhenAssetIsAssigned_ShouldThrowAssetNotAvailableExceptionAndNotSave()
    {
        // Regression for bug #2: SendToMaintenance used to allow an Assigned asset
        // through, which would have left the asset UnderMaintenance while an
        // AssetAssignment row still had ReturnedAt == null. Caller must close the
        // active assignment first (via ReturnAssetHandler).
        var asset = new AssetBuilder().BuildAssigned();
        await _uow.Assets.AddAsync(asset);

        var command = ValidCommand(asset.Id);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<AssetNotAvailableException>();
        _uow.SaveChangesCallCount.Should().Be(0);
        _uow.MaintenanceRecords.All.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WhenAnonymous_ShouldThrowUnauthorizedAccessExceptionAndNotSave()
    {
        // P1.5 hard requirement: no anonymous maintenance creation.
        // The controller's [Authorize] attribute normally enforces this,
        // but the handler re-checks defensively.
        _userContext.UserId = null;

        var asset = new AssetBuilder().Build();
        await _uow.Assets.AddAsync(asset);

        var command = ValidCommand(asset.Id);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        _uow.SaveChangesCallCount.Should().Be(0);
        _uow.MaintenanceRecords.All.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WithVendorId_ShouldPersistVendorIdOnRecord()
    {
        var asset = new AssetBuilder().Build();
        await _uow.Assets.AddAsync(asset);

        var vendorId = Guid.NewGuid();
        var command = ValidCommand(asset.Id, vendorId);

        await CreateHandler().Handle(command, default);

        var record = _uow.MaintenanceRecords.All.Single();
        record.VendorId.Should().Be(vendorId);
    }
}