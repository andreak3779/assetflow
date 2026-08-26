using System;

namespace AssetFlow.Domain.Exceptions;

public class AssetNotAvailableException : DomainException
{
    public AssetNotAvailableException()
        : base("Asset is not available")
    {
    }
    public AssetNotAvailableException(Guid id)
        : base($"Asset with ID {id} is not available.")
    {
    }
    public AssetNotAvailableException(string message)
        : base(message)
    {
    }

}