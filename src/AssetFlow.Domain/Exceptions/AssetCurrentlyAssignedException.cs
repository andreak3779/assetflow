using System;

namespace AssetFlow.Domain.Exceptions;

public sealed class AssetCurrentlyAssignedException : Exception
{
    public Guid AssetId { get; }

    public AssetCurrentlyAssignedException()
        : base($"Asset is currently assigned and cannot be modified.")
    {
        
    }
}
