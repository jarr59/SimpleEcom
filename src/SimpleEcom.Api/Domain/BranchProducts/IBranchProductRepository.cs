using SimpleEcom.Api.Domain.Branches;
using SimpleEcom.Api.Domain.Products;

namespace SimpleEcom.Api.Domain.BranchProducts;

public interface IBranchProductRepository
{
    Task<BranchProduct?> GetAsync(BranchId branchId, ProductId productId, CancellationToken cancellationToken = default);

    /// <summary>Excepciones de surtido y precio de una sucursal (los productos sin fila se venden al precio base).</summary>
    Task<IReadOnlyList<BranchProduct>> GetByBranchAsync(BranchId branchId, CancellationToken cancellationToken = default);

    Task AddAsync(BranchProduct branchProduct, CancellationToken cancellationToken = default);
    Task UpdateAsync(BranchProduct branchProduct, CancellationToken cancellationToken = default);
    Task RemoveAsync(BranchProduct branchProduct, CancellationToken cancellationToken = default);
}
