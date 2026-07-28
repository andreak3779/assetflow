using AssetFlow.Domain.Interfaces;
namespace AssetFlow.Tests.Fakes;
public class FakeDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow { get; set; } = new DateTimeOffset(2026, 1, 15, 9, 0, 0, TimeSpan.Zero);
    public void AdvanceBy(TimeSpan duration) => UtcNow = UtcNow.Add(duration);
    public void SetTo(DateTimeOffset dateTime) => UtcNow = dateTime;
}
