using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Commands;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// P2 close-out: applies <see cref="UpdateVendorCommand"/> to an
/// existing vendor. Returns <c>true</c> on success; throws
/// <see cref="KeyNotFoundException"/> if no vendor matches
/// <c>request.VendorId</c> (the global exception middleware maps it
/// to a 404 ProblemDetails response).
/// </summary>
public class UpdateVendorHandler : IRequestHandler<UpdateVendorCommand, bool>
{
    private readonly IUnitOfWork _uow;

    public UpdateVendorHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<bool> Handle(
        UpdateVendorCommand request, CancellationToken cancellationToken)
    {
        var vendor = await _uow.Vendors.GetByIdAsync(request.VendorId, cancellationToken);
        if (vendor is null)
            throw new KeyNotFoundException(
                $"Vendor '{request.VendorId}' was not found.");

        vendor.UpdateDetails(request.Name, request.ContactEmail, request.Phone);

        _uow.Vendors.Update(vendor);
        await _uow.SaveChangesAsync(cancellationToken);

        return true;
    }
}
