namespace AssetFlow.Domain.Interfaces;
public interface IDateTimeProvider
{
    DateTimeOffset UtcNow { get; }
}