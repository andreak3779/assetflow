using AssetFlow.Domain.Entities;
using AssetFlow.Application.Abstractions;

namespace AssetFlow.Tests.Fakes;

public class FakeVendorRepository : IVendorRepository
{
    private readonly List<Vendor> _store = new();

    public Task<Vendor?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(_store.FirstOrDefault(v => v.Id == id));

    public Task<IReadOnlyList<Vendor>> GetAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Vendor>>(_store.ToList());

    public Task AddAsync(Vendor vendor, CancellationToken cancellationToken = default)
    {
        _store.Add(vendor);
        return Task.CompletedTask;
    }

    public void Update(Vendor vendor)
    {
        // Reference already in store.
    }

    public IReadOnlyList<Vendor> All => _store.AsReadOnly();

    public void Clear() => _store.Clear();
}
