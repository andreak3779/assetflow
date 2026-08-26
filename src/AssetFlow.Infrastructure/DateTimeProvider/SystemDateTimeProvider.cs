using AssetFlow.Domain.Interfaces;

namespace AssetFlow.Infrastructure.DateTimeProvider;

/// <summary>
/// Production <see cref="IDateTimeProvider"/>: returns the real wall clock.
/// Registered as a singleton in <c>AddInfrastructureServices</c> so every
/// domain operation that needs a timestamp gets the same clock instance.
///
/// Tests substitute <see cref="AssetFlow.Tests.Fakes.FakeDateTimeProvider"/>
/// to make time deterministic.
/// </summary>
public class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
