using MediatR;

namespace AssetFlow.Application.Commands;

/// <summary>
/// Command to register a new vendor.
/// </summary>
public record CreateVendorCommand(
    string Name,
    string ContactEmail,
    string Phone) : IRequest<Guid>;