using AssetFlow.Domain.Entities;
using AssetFlow.Application.Abstractions;

namespace AssetFlow.Tests.Fakes;

public class FakeCategoryRepository : ICategoryRepository
{
    private readonly List<Category> _store = new();

    public Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(_store.FirstOrDefault(c => c.Id == id));

    public Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Category>>(_store.ToList());

    public Task AddAsync(Category category, CancellationToken cancellationToken = default)
    {
        _store.Add(category);
        return Task.CompletedTask;
    }

    public void Update(Category category)
    {
        // Reference already in store.
    }

    public IReadOnlyList<Category> All => _store.AsReadOnly();

    public void Clear() => _store.Clear();
}
