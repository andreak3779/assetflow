using AssetFlow.Application.Abstractions;
using AssetFlow.Domain.Entities;
using AssetFlow.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Repositories;

public class VendorRepository : IVendorRepository
{
    private readonly AssetFlowDbContext _db;

    public VendorRepository(AssetFlowDbContext db) => _db = db;

    public async Task<Vendor?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await _db.Vendors.FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Vendor>> GetAllAsync(CancellationToken cancellationToken = default)
        => await _db.Vendors.OrderBy(v => v.Name).ToListAsync(cancellationToken);

    public async Task AddAsync(Vendor vendor, CancellationToken cancellationToken = default)
        => await _db.Vendors.AddAsync(vendor, cancellationToken);

    public void Update(Vendor vendor) => _db.Vendors.Update(vendor);
}