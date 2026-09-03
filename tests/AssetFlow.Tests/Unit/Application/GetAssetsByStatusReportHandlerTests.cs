using AssetFlow.Application.Dtos;
using AssetFlow.Application.Handlers;
using AssetFlow.Application.Queries;
using AssetFlow.Domain.Enums;
using AssetFlow.Tests.Builders;
using AssetFlow.Tests.Fakes;
using FluentAssertions;
using MediatR;

namespace AssetFlow.Tests.Unit.Application;

/// <summary>
/// TDD specs for <see cref="GetAssetsByStatusReportHandler"/>.
/// The handler is read-only — it never calls SaveChanges.
/// </summary>
public class GetAssetsByStatusReportHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();

    private IRequestHandler<GetAssetsByStatusReportQuery, AssetsByStatusReportDto> CreateHandler() =>
        new GetAssetsByStatusReportHandler(_uow);

    [Fact]
    public async Task Handle_WithEmptyFleet_ShouldReturnAllStatusesWithZeroCount()
    {
        var result = await CreateHandler().Handle(new GetAssetsByStatusReportQuery(), default);

        result.Rows.Should().HaveCount(Enum.GetValues<AssetStatus>().Length);
        result.Rows.Should().AllSatisfy(r => r.Count.Should().Be(0));
        // Every AssetStatus value must be present (legend completeness).
        Enum.GetValues<AssetStatus>().Should().AllSatisfy(s =>
            result.Rows.Should().Contain(r => r.Status == s.ToString()));
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_WithMixedFleet_ShouldReturnCorrectCountsPerStatus()
    {
        // Seed: 2 Available (built with no transitions), 1 Assigned (AssignTo),
        // 1 UnderMaintenance (SendToMaintenance), 1 Retired (Retire), 0 Disposed.
        await _uow.Assets.AddAsync(new AssetBuilder().Build());
        await _uow.Assets.AddAsync(new AssetBuilder().Build());

        var assigned = new AssetBuilder().Build();
        assigned.AssignTo(Guid.NewGuid());
        await _uow.Assets.AddAsync(assigned);

        var maintenance = new AssetBuilder().Build();
        maintenance.SendToMaintenance();
        await _uow.Assets.AddAsync(maintenance);

        var retired = new AssetBuilder().Build();
        retired.Retire();
        await _uow.Assets.AddAsync(retired);

        var result = await CreateHandler().Handle(new GetAssetsByStatusReportQuery(), default);

        result.Rows.Single(r => r.Status == nameof(AssetStatus.Available)).Count.Should().Be(2);
        result.Rows.Single(r => r.Status == nameof(AssetStatus.Assigned)).Count.Should().Be(1);
        result.Rows.Single(r => r.Status == nameof(AssetStatus.UnderMaintenance)).Count.Should().Be(1);
        result.Rows.Single(r => r.Status == nameof(AssetStatus.Retired)).Count.Should().Be(1);
        result.Rows.Single(r => r.Status == nameof(AssetStatus.Disposed)).Count.Should().Be(0);
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_ShouldReturnRowsInAssetStatusDeclarationOrder()
    {
        // Stable order matters: the chart legend is rendered from this list,
        // and re-ordering between calls would visibly flicker for the user.
        var result = await CreateHandler().Handle(new GetAssetsByStatusReportQuery(), default);

        var orderedNames = Enum.GetValues<AssetStatus>().Select(s => s.ToString()).ToList();
        result.Rows.Select(r => r.Status).Should().Equal(orderedNames);
    }
}
