using AssetFlow.Application.Commands;
using AssetFlow.Application.Handlers;
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using AssetFlow.Tests.Builders;
using AssetFlow.Tests.Fakes;
using FluentAssertions;
using MediatR;

namespace AssetFlow.Tests.Unit.Application;

/// <summary>
/// TDD specs for <see cref="CreateAssetIssueHandler"/>.
/// Creates an <c>AssetIssue</c> in the <c>Open</c> status.
///
/// P3.7: the reporter is derived from the authenticated caller's linked
/// Employee row (via <see cref="IUserContext"/> + the
/// <c>ApplicationUser.EmployeeId</c> -> <c>Employee.Id</c> bridge), so
/// the command no longer carries a reporter id.
/// </summary>
public class CreateAssetIssueHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeDateTimeProvider _clock = new();
    private readonly FakeUserContext _userContext = new();

    private IRequestHandler<CreateAssetIssueCommand, Guid> CreateHandler() =>
        new CreateAssetIssueHandler(_uow, _clock, _userContext);

    /// <summary>
    /// Links the fake user context to an employee row so the handler can
    /// resolve the reporter.
    /// </summary>
    private async Task<Employee> LinkCallerToEmployeeAsync()
    {
        var reporter = new EmployeeBuilder().Build();
        await _uow.Employees.AddAsync(reporter);
        _uow.Employees.UserIdToEmployeeId[FakeUserContext.DefaultUserId] = reporter.Id;
        return reporter;
    }

    [Fact]
    public async Task Handle_WhenAssetAndReporterExist_ShouldCreateIssueInOpenStatus()
    {
        // Arrange
        var asset = new AssetBuilder().Build();
        await _uow.Assets.AddAsync(asset);

        var reporter = await LinkCallerToEmployeeAsync();

        var command = new CreateAssetIssueCommand(
            AssetId: asset.Id,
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
        // P2.3: the reporter is resolved from the caller, so the asset
        // check fires first. The caller IS linked to an employee here so
        // the two failure modes don't get conflated.
        await LinkCallerToEmployeeAsync();

        var command = new CreateAssetIssueCommand(
            AssetId: Guid.NewGuid(),
            Title: "Some title",
            Description: "Some description that is long enough",
            Priority: IssuePriority.Medium);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<KeyNotFoundException>();
        _uow.SaveChangesCallCount.Should().Be(0);
        _uow.AssetIssues.All.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WhenCallerHasNoEmployeeLink_ShouldThrowUnauthorizedAccessExceptionAndNotSave()
    {
        // P3.7: the reporter comes from the caller's linked Employee row.
        // An authenticated user with no link cannot be attributed, so the
        // request is refused (403) instead of creating a dangling FK.
        var asset = new AssetBuilder().Build();
        await _uow.Assets.AddAsync(asset);

        var command = new CreateAssetIssueCommand(
            AssetId: asset.Id,
            Title: "Some title",
            Description: "Some description that is long enough",
            Priority: IssuePriority.Medium);

        var act = async () => await CreateHandler().Handle(command, default);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        _uow.SaveChangesCallCount.Should().Be(0);
        _uow.AssetIssues.All.Should().BeEmpty();
    }
}