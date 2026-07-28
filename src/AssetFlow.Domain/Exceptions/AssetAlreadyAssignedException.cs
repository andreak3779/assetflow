using System.Diagnostics;

namespace AssetFlow.Domain.Exceptions;

public class AssetAlreadyAssignedException : Exception
{
    public AssetAlreadyAssignedException(Guid id)
        : base($"Asset with ID {id} is already assigned.")
    {
    }

    
}
