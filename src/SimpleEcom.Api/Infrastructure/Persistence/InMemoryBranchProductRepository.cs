using System.Collections.Concurrent;
using SimpleEcom.Api.Domain.BranchProducts;
using SimpleEcom.Api.Domain.Branches;
using SimpleEcom.Api.Domain.Products;

namespace SimpleEcom.Api.Infrastructure.Persistence;

/// <summary>Excepciones de surtido y precio en memoria. Se usa solo como doble en los tests.</summary>
public sealed class InMemoryBranchProductRepository : IBranchProductRepository
{
    private readonly ConcurrentDictionary<BranchProductId, BranchProduct> _items = new();

    public int Count => _items.Count;

    public Task<BranchProduct?> GetAsync(BranchId branchId, ProductId productId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.Values.FirstOrDefault(bp => bp.BranchId == branchId && bp.ProductId == productId));

    public Task<IReadOnlyList<BranchProduct>> GetByBranchAsync(BranchId branchId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<BranchProduct>>(_items.Values.Where(bp => bp.BranchId == branchId).ToList());

    public Task AddAsync(BranchProduct branchProduct, CancellationToken cancellationToken = default)
    {
        _items[branchProduct.Id] = branchProduct;
        return Task.CompletedTask;
    }

    public Task UpdateAsync(BranchProduct branchProduct, CancellationToken cancellationToken = default)
    {
        _items[branchProduct.Id] = branchProduct;
        return Task.CompletedTask;
    }

    public Task RemoveAsync(BranchProduct branchProduct, CancellationToken cancellationToken = default)
    {
        _items.TryRemove(branchProduct.Id, out _);
        return Task.CompletedTask;
    }
}
