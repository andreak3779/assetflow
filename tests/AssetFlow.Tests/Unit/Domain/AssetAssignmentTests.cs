using AssetFlow.Domain.Entities;
using AssetFlow.Domain.Exceptions;
using AssetFlow.Domain.Interfaces;
using AssetFlow.Tests.Builders;
using AssetFlow.Tests.Fakes;
using FluentAssertions;
namespace AssetFlow.Tests.Unit.Domain;

public class AssetAssignmentTests
{
    private readonly FakeDateTimeProvider _clock = new();
    private static AssetAssignment CreateAssetAssignment(string assignedByUser = "user-1", FakeDateTimeProvider? clock = null)
    {
        return new AssetAssignmentBuilder()
            .ForAsset(Guid.NewGuid())
            .ForEmployee(Guid.NewGuid())
            .ForAssignedBy(assignedByUser)
            .WithClock(clock ?? new FakeDateTimeProvider())
            .Build();
    }

    [Fact]
    public void Create_ShouldBeActive_WithAssignedAtFromDateTimeProvider()
    {
        var assignment = CreateAssetAssignment("user-1", _clock);
        assignment.IsActive.Should().BeTrue();
        assignment.AssignedAt.Should().Be(_clock.UtcNow);
        assignment.ReturnedAt.Should().BeNull();
    }
    [Fact]
    public void Close_WhenActive_ShouldSetReturnedAtAndBeInactive()
    {
        var assignment = CreateAssetAssignment("user-1", _clock);
        _clock.AdvanceBy(TimeSpan.FromDays(30));
        assignment.Return("user-2", _clock);
        assignment.IsActive.Should().BeFalse();
        assignment.ReturnedAt.Should().Be(_clock.UtcNow);
        assignment.ReturnedByUserId.Should().Be("user-2");
    }
    [Fact]
    public void Return_WhenAlreadyClosed_ShouldThrowAssignmentAlreadyReturnedException()
    {
        // Bug #8: this used to throw InvalidOperationException, breaking the
        // symmetry with the other domain transitions. The new exception derives
        // from DomainException so it maps to HTTP 409 Conflict via the P0.2
        // global exception middleware.
        var assignment = CreateAssetAssignment("user-1", _clock);
        assignment.Return("user-2", _clock);
        var act = () => assignment.Return("user-3", _clock);
        act.Should().Throw<AssignmentAlreadyReturnedException>()
            .WithMessage("*already been returned*");
    }

    [Fact]
    public void Create_WithNotes_ShouldRecordThemOnTheAssignment()
    {
        // P2.2: notes captured at assignment time are part of the audit
        // trail and survive Return — they're immutable once set.
        var assignment = new AssetAssignmentBuilder()
            .WithNotes("Replacing failed laptop AST-00012")
            .Build();

        assignment.Notes.Should().Be("Replacing failed laptop AST-00012");

        assignment.Return("user-2", _clock);
        assignment.Notes.Should().Be("Replacing failed laptop AST-00012");
    }

    [Fact]
    public void Create_WithoutNotes_ShouldDefaultToNull()
    {
        var assignment = CreateAssetAssignment("user-1", _clock);

        assignment.Notes.Should().BeNull();
    }
}