using AssetFlow.Application.Abstractions;
using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Enums;
using AssetFlow.Domain.ValueObjects;
using AssetFlow.Infrastructure.Data;
using AssetFlow.Tests.Fakes;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Tests.Unit.Persistence;

/// <summary>
/// P3 close-out: tests for the audit-trail override on
/// <see cref="AssetFlowDbContext.SaveChangesAsync(CancellationToken)"/>.
/// Uses SQLite in-memory (open shared connection) so the schema is
/// stable across contexts in the same test, matching the production
/// DbContext config without the Cosmos emulator dependency.
/// </summary>
public class AuditLogTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<AssetFlowDbContext> _options;

    public AuditLogTests()
    {
        // Open a shared SQLite in-memory connection. Without this the
        // in-memory database dies between contexts and EnsureCreated
        // runs against an empty schema every time.
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<AssetFlowDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var ctx = NewContext(new FakeUserContext { UserId = "user-1" });
        ctx.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    private AssetFlowDbContext NewContext(IUserContext? userContext) =>
        new(_options, userContext);

    /// <summary>
    /// Each test starts from a clean slate. SQLite has no TRUNCATE,
    /// so we delete the rows — the audit rows from the constructor's
    /// schema-setup context (none in this class, but kept for symmetry
    /// with EfRepositoryTests) plus any leftovers from sibling tests
    /// would otherwise leak.
    /// </summary>
    private async Task ResetAsync(AssetFlowDbContext ctx)
    {
        ctx.AuditLogs.RemoveRange(await ctx.AuditLogs.ToListAsync());
        ctx.Vendors.RemoveRange(await ctx.Vendors.ToListAsync());
        ctx.Categories.RemoveRange(await ctx.Categories.ToListAsync());
        ctx.Departments.RemoveRange(await ctx.Departments.ToListAsync());
        ctx.Assets.RemoveRange(await ctx.Assets.ToListAsync());
        await ctx.SaveChangesAsync();
    }

    [Fact]
    public async Task SaveChangesAsync_OnAdd_ShouldEmitAuditRowWithSnapshot()
    {
        await using var ctx = NewContext(new FakeUserContext { UserId = "alice" });
        await ResetAsync(ctx);
        var vendor = Vendor.Create("Acme", "sales@acme.example.com", "555-1234");
        ctx.Vendors.Add(vendor);

        await ctx.SaveChangesAsync();

        var audit = await ctx.AuditLogs.AsNoTracking().SingleAsync();
        audit.EntityName.Should().Be(nameof(Vendor));
        audit.EntityId.Should().Be(vendor.Id.ToString());
        audit.Action.Should().Be(AuditAction.Added);
        audit.UserId.Should().Be("alice");
        audit.Changes.Should().BeNull();
        audit.Snapshot.Should().NotBeNullOrEmpty();
        audit.Snapshot!.Should().Contain("Acme");
    }

    [Fact]
    public async Task SaveChangesAsync_OnModify_ShouldEmitAuditRowWithDiffOnly()
    {
        Guid vendorId;
        await using (var seed = NewContext(new FakeUserContext { UserId = "seed" }))
        {
            await ResetAsync(seed);
            var v = Vendor.Create("Old Name", "old@example.com", "555-0000");
            seed.Vendors.Add(v);
            await seed.SaveChangesAsync();
            vendorId = v.Id;
        }

        await using var ctx = NewContext(new FakeUserContext { UserId = "bob" });
        var vendor = await ctx.Vendors.SingleAsync();
        vendor.UpdateDetails("New Name", "new@example.com", "555-9999");
        await ctx.SaveChangesAsync();

        var row = await ctx.AuditLogs
            .AsNoTracking()
            .Where(a => a.Action == AuditAction.Modified)
            .SingleAsync();

        row.EntityName.Should().Be(nameof(Vendor));
        row.UserId.Should().Be("bob");
        row.Changes.Should().NotBeNullOrEmpty();
        row.Changes!.Should().Contain("Name").And.Contain("ContactEmail");
    }

    [Fact]
    public async Task SaveChangesAsync_OnRemove_ShouldEmitAuditRowWithOriginalSnapshot()
    {
        Guid vendorId;
        await using (var seed = NewContext(new FakeUserContext { UserId = "seed" }))
        {
            await ResetAsync(seed);
            var v = Vendor.Create("Doomed Vendor", "x@example.com", "555-0000");
            seed.Vendors.Add(v);
            await seed.SaveChangesAsync();
            vendorId = v.Id;
        }

        await using var ctx = NewContext(new FakeUserContext { UserId = "carol" });
        var vendor = await ctx.Vendors.SingleAsync(v => v.Id == vendorId);
        ctx.Vendors.Remove(vendor);
        await ctx.SaveChangesAsync();

        var row = await ctx.AuditLogs
            .AsNoTracking()
            .Where(a => a.Action == AuditAction.Removed)
            .SingleAsync();
        row.EntityName.Should().Be(nameof(Vendor));
        row.EntityId.Should().Be(vendorId.ToString());
        row.UserId.Should().Be("carol");
        row.Snapshot.Should().NotBeNullOrEmpty();
        row.Snapshot!.Should().Contain("Doomed Vendor");
    }

    [Fact]
    public async Task SaveChangesAsync_OnMultipleChanges_ShouldEmitOneRowPerChange()
    {
        await using var ctx = NewContext(new FakeUserContext { UserId = "dave" });
        await ResetAsync(ctx);
        ctx.Vendors.Add(Vendor.Create("Vendor One", "one@example.com", ""));
        ctx.Categories.Add(Category.Create("Cat One", "for tests"));
        ctx.Departments.Add(Department.Create("Dept One", "D1"));

        await ctx.SaveChangesAsync();

        var rows = await ctx.AuditLogs.AsNoTracking().ToListAsync();
        rows.Should().HaveCount(3);
        rows.Select(r => r.EntityName)
            .Should().BeEquivalentTo(new[] { "Vendor", "Category", "Department" });
        rows.Should().OnlyContain(r => r.Action == AuditAction.Added);
    }

    [Fact]
    public async Task SaveChangesAsync_WhenAnonymous_ShouldStampNullUserId()
    {
        // An anonymous user context (the runtime path that runs
        // background work like SeedDataHostedService). The audit row
        // records the absence of a user — that's important context
        // for the auditors.
        await using var ctx = NewContext(new FakeUserContext { UserId = null });
        await ResetAsync(ctx);
        ctx.Categories.Add(Category.Create("Anon", "for tests"));

        await ctx.SaveChangesAsync();

        var row = await ctx.AuditLogs.AsNoTracking().SingleAsync();
        row.UserId.Should().BeNull();
    }

    [Fact]
    public async Task SaveChangesAsync_OnUnchangedEntity_ShouldNotEmitAuditRow()
    {
        await using (var seed = NewContext(new FakeUserContext()))
        {
            await ResetAsync(seed);
            seed.Vendors.Add(Vendor.Create("Quiet", "q@example.com", ""));
            await seed.SaveChangesAsync();
        }

        await using var ctx = NewContext(new FakeUserContext());
        // Fetch but don't modify — just call SaveChangesAsync to flush
        // any tracker churn. The audit-logic should be a no-op when
        // nothing changed.
        var _ = await ctx.Vendors.SingleAsync();
        await ctx.SaveChangesAsync();

        var rows = await ctx.AuditLogs.AsNoTracking().ToListAsync();
        // Only the seed row should be present.
        rows.Should().ContainSingle();
        rows[0].Action.Should().Be(AuditAction.Added);
    }

    [Fact]
    public async Task SaveChangesAsync_AuditLogItself_ShouldNotBeAudited()
    {
        await using var ctx = NewContext(new FakeUserContext());
        await ResetAsync(ctx);
        // Manually attach an audit row — this should NOT cause a
        // recursion into another audit row.
        var row = AuditLog.ForModified("Asset", Guid.NewGuid().ToString(), "eve",
            "{}");
        ctx.AuditLogs.Add(row);

        await ctx.SaveChangesAsync();

        var allRows = await ctx.AuditLogs.AsNoTracking().ToListAsync();
        allRows.Should().ContainSingle();
        allRows[0].Should().BeEquivalentTo(row, opts => opts
            .Excluding(a => a.Timestamp)
            .ComparingByMembers<AuditLog>());
    }

    [Fact]
    public async Task SaveChangesAsync_AcrossManyEntityTypes_ShouldRecordCorrectEntityNames()
    {
        // Smoke test that the tracker dispatches by runtime type name
        // (not base type) so each row carries the leaf entity name.
        await using var ctx = NewContext(new FakeUserContext { UserId = "frank" });
        await ResetAsync(ctx);
        var category = Category.Create("Audit Test Cat", "for tests");
        ctx.Categories.Add(category);
        await ctx.SaveChangesAsync();

        var asset = Asset.Create(AssetTag.Create("AST-77777"), "Laptop",
            vendorId: null, categoryId: category.Id);
        ctx.Assets.Add(asset);

        await ctx.SaveChangesAsync();

        var row = await ctx.AuditLogs
            .AsNoTracking()
            .Where(a => a.EntityName == nameof(Asset))
            .SingleAsync();
        row.EntityName.Should().Be(nameof(Asset));
        row.Snapshot.Should().Contain("Laptop");
    }
}
