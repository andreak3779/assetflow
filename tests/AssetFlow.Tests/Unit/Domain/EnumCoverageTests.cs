namespace AssetFlow.Tests.Unit.Domain;

using AssetFlow.Domain.Enums;
using FluentAssertions;

/// <summary>
/// Sanity tests for enum declarations. These exist so a typo in a value
/// name (e.g. <c>Repiar</c> instead of <c>Repair</c>) shows up in CI instead
/// of as a runtime miss in a switch expression.
/// </summary>
public class EnumCoverageTests
{
    [Fact]
    public void MaintenanceType_ShouldDeclareExpectedValues()
    {
        var names = Enum.GetNames<MaintenanceType>();

        names.Should().BeEquivalentTo(new[] { "Repair", "Upgrade", "Inspection", "Replacement" });
    }

    [Fact]
    public void MaintenanceType_ShouldHaveExplicitIntegerValues()
    {
        // Explicit values matter: the integer is the storage representation in Cosmos.
        // If anyone reorders or removes a value, this test fails.
        ((int)MaintenanceType.Repair).Should().Be(0);
        ((int)MaintenanceType.Upgrade).Should().Be(1);
        ((int)MaintenanceType.Inspection).Should().Be(2);
        ((int)MaintenanceType.Replacement).Should().Be(3);
    }

    [Fact]
    public void IssuePriority_ShouldDeclareExpectedValues()
    {
        var names = Enum.GetNames<IssuePriority>();

        names.Should().BeEquivalentTo(new[] { "Low", "Medium", "High", "Critical" });
    }

    [Fact]
    public void IssuePriority_ShouldHaveExplicitIntegerValues()
    {
        ((int)IssuePriority.Low).Should().Be(0);
        ((int)IssuePriority.Medium).Should().Be(1);
        ((int)IssuePriority.High).Should().Be(2);
        ((int)IssuePriority.Critical).Should().Be(3);
    }

    [Fact]
    public void UserRole_ShouldStillDeclareExpectedValues()
    {
        // Regression net for P2.1 — confirms P1.1 enum stayed put.
        var names = Enum.GetNames<UserRole>();

        names.Should().BeEquivalentTo(new[] { "Admin", "Manager", "Employee", "Auditor" });
    }
}
