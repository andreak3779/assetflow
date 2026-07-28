using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Commands;
using AssetFlow.Domain.Entities;
using MediatR;

namespace AssetFlow.Application.Handlers;

/// <summary>
/// Creates a new <see cref="Vendor"/>. Domain factory validates name and email format.
/// </summary>
public class CreateVendorHandler : IRequestHandler<CreateVendorCommand, Guid>
{
    private readonly IUnitOfWork _uow;

    public CreateVendorHandler(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<Guid> Handle(CreateVendorCommand request, CancellationToken cancellationToken)
    {
        var vendor = Vendor.Create(request.Name, request.ContactEmail, request.Phone);

        await _uow.Vendors.AddAsync(vendor, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return vendor.Id;
    }
}