using SimpleEcom.Api.Common.Endpoints;
using SimpleEcom.Api.Domain.BranchProducts;
using SimpleEcom.Api.Domain.Branches;
using SimpleEcom.Api.Domain.Products;
using SimpleEcom.Shared.Contracts.Products;

namespace SimpleEcom.Api.Features.Products.GetProducts;

public sealed class GetProductsHandler(IProductRepository repository, IBranchProductRepository branchProducts)
{
    /// <param name="search">Texto a buscar en nombre o SKU (opcional).</param>
    /// <param name="isActive">Filtra por estado; null devuelve todos.</param>
    /// <param name="branchId">
    /// Catálogo de una sucursal: aplica sus precios y quita lo que no vende. Una sucursal desconocida no tiene
    /// excepciones, así que devuelve el catálogo con precios base.
    /// </param>
    public async Task<IReadOnlyList<ProductResponse>> HandleAsync(
        string? search = null,
        bool? isActive = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var products = await repository.GetAllAsync(cancellationToken);

        var query = products.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p =>
                p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                p.Sku.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        if (isActive is not null)
        {
            query = query.Where(p => p.IsActive == isActive);
        }

        if (branchId is null)
        {
            return query.Select(p => p.ToResponse()).ToList();
        }

        var settings = (await branchProducts.GetByBranchAsync(new BranchId(branchId.Value), cancellationToken))
            .ToDictionary(bp => bp.ProductId);

        return query
            .Select(p => p.ToResponse(settings.GetValueOrDefault(p.Id)))
            .Where(p => p.IsListed)
            .ToList();
    }
}

public sealed class GetProductsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("products", async (string? search, bool? isActive, Guid? branchId, GetProductsHandler handler, CancellationToken ct) =>
                Results.Ok(await handler.HandleAsync(search, isActive, branchId, ct)))
            .WithName("GetProducts")
            .WithTags("Products")
            .Produces<IReadOnlyList<ProductResponse>>();
}
