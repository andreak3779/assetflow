using AssetFlow.Application.Dtos;
using MediatR;

namespace AssetFlow.Application.Commands;

/// <summary>
/// Command to update an existing asset's descriptive fields. Status
/// transitions go through Assign/Return/Maintenance/Retire/Dispose, NOT
/// this command.
/// </summary>
public record UpdateAssetCommand(
    Guid AssetId,
    string Name,
    Guid? VendorId,
    Guid CategoryId,
    string? SerialNumber,
    string? Model,
    string? Description,
    DateTimeOffset? PurchaseDate,
    decimal? PurchaseCost,
    DateOnly? WarrantyExpiry,
    string? Notes) : IRequest<Guid>;