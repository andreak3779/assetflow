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
/// TDD specs for <see cref="GetWarrantyExpiringReportHandler"/>.
/// The handler is read-only. "Today" is injected via FakeDateTimeProvider
/// so tests can pin / advance it deterministically.
/// </summary>
public class GetWarrantyExpiringReportHandlerTests
{
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeDateTimeProvider _clock = new();

    private IRequestHandler<GetWarrantyExpiringReportQuery, WarrantyExpiringReportDto> CreateHandler() =>
        new GetWarrantyExpiringReportHandler(_uow, _clock);

    private static DateOnly Today => new(2026, 1, 15);

    [Fact]
    public async Task Handle_WithNoExpiringAssets_ShouldReturnEmptyRows()
    {
        // Seed an asset with a warranty far in the future (out of window).
        await _uow.Assets.AddAsync(new AssetBuilder()
            .WithWarrantyExpiry(Today.AddDays(400))
            .Build());

        var result = await CreateHandler().Handle(new GetWarrantyExpiringReportQuery(30), default);

        result.Rows.Should().BeEmpty();
        result.WithinDays.Should().Be(30);
        _uow.SaveChangesCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_ShouldReturnOnlyAvailableAssetsExpiringInWindow()
    {
        // Available + within window (10 days out) — INCLUDE
        var inWindow = new AssetBuilder()
            .WithTag("AST-00010")
            .WithWarrantyExpiry(Today.AddDays(10))
            .Build();
        await _uow.Assets.AddAsync(inWindow);

        // Available + just outside window (60 days out, default 30) — EXCLUDE
        await _uow.Assets.AddAsync(new AssetBuilder()
            .WithTag("AST-00011")
            .WithWarrantyExpiry(Today.AddDays(60))
            .Build());

        // Retired + within window — EXCLUDE (sunk cost, not actionable)
        var retired = new AssetBuilder()
            .WithTag("AST-00012")
            .WithWarrantyExpiry(Today.AddDays(5))
            .Build();
        retired.Retire();
        await _uow.Assets.AddAsync(retired);

        // No warranty — EXCLUDE (no warranty, no expiry)
        await _uow.Assets.AddAsync(new AssetBuilder().WithTag("AST-00013").Build());

        var result = await CreateHandler().Handle(new GetWarrantyExpiringReportQuery(30), default);

        result.Rows.Should().HaveCount(1);
        result.Rows[0].AssetId.Should().Be(inWindow.Id);
        result.Rows[0].AssetTag.Should().Be("AST-00010");
        result.Rows[0].DaysUntilExpiry.Should().Be(10);
    }

    [Fact]
    public async Task Handle_ShouldOrderRowsByExpiryAscending()
    {
        await _uow.Assets.AddAsync(new AssetBuilder()
            .WithTag("AST-00020")
            .WithWarrantyExpiry(Today.AddDays(20))
            .Build());
        await _uow.Assets.AddAsync(new AssetBuilder()
            .WithTag("AST-00005")
            .WithWarrantyExpiry(Today.AddDays(5))
            .Build());
        await _uow.Assets.AddAsync(new AssetBuilder()
            .WithTag("AST-00015")
            .WithWarrantyExpiry(Today.AddDays(15))
            .Build());

        var result = await CreateHandler().Handle(new GetWarrantyExpiringReportQuery(30), default);

        result.Rows.Select(r => r.AssetTag).Should().Equal("AST-00005", "AST-00015", "AST-00020");
    }

    [Fact]
    public async Task Handle_WithWindowBoundaryToday_ShouldIncludeAssetExpiringToday()
    {
        // P3.1.b: window is inclusive on both ends. An asset expiring
        // today is the most-actionable signal — it must appear.
        await _uow.Assets.AddAsync(new AssetBuilder()
            .WithTag("AST-00099")
            .WithWarrantyExpiry(Today)
            .Build());

        var result = await CreateHandler().Handle(new GetWarrantyExpiringReportQuery(30), default);

        result.Rows.Should().HaveCount(1);
        result.Rows[0].DaysUntilExpiry.Should().Be(0);
    }

    [Fact]
    public async Task Handle_ShouldExcludeAssetsExpiringInThePast()
    {
        // P3.1.b: report is forward-looking. An asset whose warranty
        // expired last week is a sunk cost, not an actionable risk.
        await _uow.Assets.AddAsync(new AssetBuilder()
            .WithTag("AST-00077")
            .WithWarrantyExpiry(Today.AddDays(-7))
            .Build());

        var result = await CreateHandler().Handle(new GetWarrantyExpiringReportQuery(30), default);

        result.Rows.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_ShouldReflectAdvancedClock()
    {
        // Pin "today" to a fixed date in the past via FakeDateTimeProvider,
        // seed an asset whose warranty was 10 days from *that* today.
        // The handler should still report DaysUntilExpiry=10 because it
        // resolves "today" from the injected clock.
        _clock.UtcNow = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        await _uow.Assets.AddAsync(new AssetBuilder()
            .WithTag("AST-00050")
            .WithWarrantyExpiry(new DateOnly(2026, 1, 11))
            .Build());

        var result = await CreateHandler().Handle(new GetWarrantyExpiringReportQuery(30), default);

        result.Rows.Should().HaveCount(1);
        result.Rows[0].DaysUntilExpiry.Should().Be(10);
    }
}
