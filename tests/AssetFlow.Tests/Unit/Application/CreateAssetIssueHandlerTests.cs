using AssetFlow.Application.Commands;
using AssetFlow.Application.Handlers;
using AssetFlow.Domain.Enums;
using AssetFlow.Tests.Builders;
using AssetFlow.Tests.Fakes;
using FluentAssertions;
using MediatR;

namespace AssetFlow.Tests.Unit.Application;

/// <summary>
/// TDD specs for <see cref="CreateAssetIssueHandler"/>.
/// Creates an <c>AssetIssue</c> in the <c>Open</c> status.
/// </summary>
public class CreateAssetIssueHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeDateTimeProvider _clock = new();

    private IRequestHandler<CreateAssetIssueCommand, Guid> CreateHandler() =>
        new CreateAssetIssueHandler(_uow, _clock);

    [Fact]
    public async Task Handle_WhenAssetExists_ShouldCreateIssueInOpenStatus()
    {
        // Arrange
        var asset = new AssetBuilder().Build();
        await _uow.Assets.AddAsync(asset);

        var command = new CreateAssetIssueCommand(
            AssetId: asset.Id,
            ReportedBy: "employee-7",
            Description: "Laptop screen flickers intermittently.");

        // Act
        var issueId = await CreateHandler().Handle(command, default);

        // Assert
        issueId.Should().NotBeEmpty();
        _uow.AssetIssues.All.Should().HaveCount(1);
        var issue = _uow.AssetIssues.All.Single();
        issue.AssetId.Should().Be(asset.Id);
        issue.ReportedBy.Should().Be("employee-7");
        issue.Description.Should().Be("Laptop screen flickers intermittently.");
        issue.Status.Should().Be(AssetIssueStatus.Open);
        _uow.SaveChangesCallCount.Should().Be(1);
    }

    [Fact]
    public async Task Handle_WhenAssetNotFound_ShouldThrowKeyNotFoundExceptionAndNotSave()
    {
        var command = new CreateAssetIssueCommand(
            AssetId: Guid.NewGuid(),
            ReportedBy: "employee-7",
            Description: "Some description");

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<KeyNotFoundException>();
        _uow.SaveChangesCallCount.Should().Be(0);
        _uow.AssetIssues.All.Should().BeEmpty();
    }
}