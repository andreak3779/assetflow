namespace AssetFlow.Domain.Exceptions;

/// <summary>
/// Thrown by <c>CreateAssetHandler</c> when an asset with the same tag
/// already exists. The handler pre-checks uniqueness via
/// <c>IAssetRepository.TagExistsAsync</c> and throws this if it finds a
/// match; the Cosmos provider can also surface a unique-key violation at
/// SaveChanges, in which case the same exception type is thrown from a
/// try/catch around the SaveChanges call (P0.4).
///
/// Derives from <see cref="DomainException"/> so the global middleware
/// maps it to HTTP 409 Conflict.
/// </summary>
public class DuplicateAssetTagException : DomainException
{
    public string Tag { get; }

    public DuplicateAssetTagException(string tag)
        : base($"Asset tag '{tag}' is already in use.")
    {
        Tag = tag;
    }
}
