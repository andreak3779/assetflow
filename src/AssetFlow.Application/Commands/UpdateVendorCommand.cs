using MediatR;

namespace AssetFlow.Application.Commands;

/// <summary>
/// P2 close-out: command to update an existing vendor. Maps to
/// <c>PUT /api/vendors/{id}</c>. The handler returns <c>bool</c> —
/// <c>true</c> if the vendor was found and updated, <c>false</c>
/// otherwise (treated as 404 by the global exception middleware via
/// <c>KeyNotFoundException</c>).
/// </summary>
public record UpdateVendorCommand(
    Guid VendorId,
    string Name,
    string ContactEmail,
    string Phone) : IRequest<bool>;
