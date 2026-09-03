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
    public async Task Handle_WhenAssetAndReporterExist_ShouldCreateIssueInOpenStatus()
    {
        // Arrange
        var asset = new AssetBuilder().Build();
        await _uow.Assets.AddAsync(asset);

        var reporter = new EmployeeBuilder().Build();
        await _uow.Employees.AddAsync(reporter);

        var command = new CreateAssetIssueCommand(
            AssetId: asset.Id,
            ReportedByEmployeeId: reporter.Id,
            Title: "Laptop will not power on",
            Description: "Laptop screen flickers intermittently.",
            Priority: IssuePriority.High);

        // Act
        var issueId = await CreateHandler().Handle(command, default);

        // Assert
        issueId.Should().NotBeEmpty();
        _uow.AssetIssues.All.Should().HaveCount(1);
        var issue = _uow.AssetIssues.All.Single();
        issue.AssetId.Should().Be(asset.Id);
        issue.ReportedByEmployeeId.Should().Be(reporter.Id);
        issue.Title.Should().Be("Laptop will not power on");
        issue.Description.Should().Be("Laptop screen flickers intermittently.");
        issue.Priority.Should().Be(IssuePriority.High);
        issue.Status.Should().Be(AssetIssueStatus.Open);
        _uow.SaveChangesCallCount.Should().Be(1);
    }

    [Fact]
    public async Task Handle_WhenAssetNotFound_ShouldThrowKeyNotFoundExceptionAndNotSave()
    {
        // P2.3: also requires the reporter to exist — but this test
        // fails earlier on the asset check. Reporter is provided so we
        // don't conflate the two errors.
        var reporter = new EmployeeBuilder().Build();
        await _uow.Employees.AddAsync(reporter);

        var command = new CreateAssetIssueCommand(
            AssetId: Guid.NewGuid(),
            ReportedByEmployeeId: reporter.Id,
            Title: "Some title",
            Description: "Some description that is long enough",
            Priority: IssuePriority.Medium);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<KeyNotFoundException>();
        _uow.SaveChangesCallCount.Should().Be(0);
        _uow.AssetIssues.All.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WhenReporterNotFound_ShouldThrowKeyNotFoundExceptionAndNotSave()
    {
        // P2.3: ReportedByEmployeeId must reference an existing
        // employee. Without this guard, the handler would happily
        // create an issue with a dangling FK reference.
        var asset = new AssetBuilder().Build();
        await _uow.Assets.AddAsync(asset);

        var command = new CreateAssetIssueCommand(
            AssetId: asset.Id,
            ReportedByEmployeeId: Guid.NewGuid(),
            Title: "Some title",
            Description: "Some description that is long enough",
            Priority: IssuePriority.Medium);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<KeyNotFoundException>();
        _uow.SaveChangesCallCount.Should().Be(0);
        _uow.AssetIssues.All.Should().BeEmpty();
    }
}