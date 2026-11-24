using Microsoft.EntityFrameworkCore;
using SimpleEcom.Api.Domain.BranchProducts;
using SimpleEcom.Api.Domain.Branches;
using SimpleEcom.Api.Domain.Products;

namespace SimpleEcom.Api.Infrastructure.Persistence;

/// <summary>Excepciones de surtido y precio por sucursal sobre SQL Server. Cada escritura confirma sus cambios.</summary>
public sealed class SqlBranchProductRepository(SimpleEcomDbContext dbContext) : IBranchProductRepository
{
    public Task<BranchProduct?> GetAsync(BranchId branchId, ProductId productId, CancellationToken cancellationToken = default) =>
        dbContext.BranchProducts.FirstOrDefaultAsync(bp => bp.BranchId == branchId && bp.ProductId == productId, cancellationToken);

    public async Task<IReadOnlyList<BranchProduct>> GetByBranchAsync(BranchId branchId, CancellationToken cancellationToken = default) =>
        await dbContext.BranchProducts.Where(bp => bp.BranchId == branchId).ToListAsync(cancellationToken);

    public async Task AddAsync(BranchProduct branchProduct, CancellationToken cancellationToken = default)
    {
        dbContext.BranchProducts.Add(branchProduct);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(BranchProduct branchProduct, CancellationToken cancellationToken = default)
    {
        dbContext.BranchProducts.Update(branchProduct);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(BranchProduct branchProduct, CancellationToken cancellationToken = default)
    {
        dbContext.BranchProducts.Remove(branchProduct);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
