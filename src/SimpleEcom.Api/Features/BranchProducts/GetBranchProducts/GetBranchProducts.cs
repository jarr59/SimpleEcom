using SimpleEcom.Api.Common.Endpoints;
using SimpleEcom.Api.Common.Http;
using SimpleEcom.Api.Domain.BranchProducts;
using SimpleEcom.Api.Domain.Branches;
using SimpleEcom.Api.Domain.Products;
using SimpleEcom.Shared.Contracts.Branches;
using SimpleEcom.Shared.Results;

namespace SimpleEcom.Api.Features.BranchProducts.GetBranchProducts;

/// <summary>Todos los productos (activos e inactivos) con su surtido y precio en una sucursal, para el Admin.</summary>
public sealed class GetBranchProductsHandler(
    IBranchRepository branches,
    IProductRepository products,
    IBranchProductRepository branchProducts)
{
    /// <param name="search">Texto a buscar en nombre o SKU (opcional).</param>
    public async Task<Result<IReadOnlyList<BranchProductResponse>>> HandleAsync(
        Guid branchId,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var id = new BranchId(branchId);
        if (await branches.GetByIdAsync(id, cancellationToken) is null)
        {
            return BranchErrors.NotFound(id);
        }

        var settings = (await branchProducts.GetByBranchAsync(id, cancellationToken)).ToDictionary(bp => bp.ProductId);
        var query = (await products.GetAllAsync(cancellationToken)).AsEnumerable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p =>
                p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                p.Sku.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        return query
            .OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(p => p.ToBranchProductResponse(settings.GetValueOrDefault(p.Id)))
            .ToList();
    }
}

public sealed class GetBranchProductsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("branches/{branchId:guid}/products", async (Guid branchId, string? search, GetBranchProductsHandler handler, CancellationToken ct) =>
            {
                var result = await handler.HandleAsync(branchId, search, ct);
                return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem();
            })
            .WithName("GetBranchProducts")
            .WithTags("BranchProducts")
            .Produces<IReadOnlyList<BranchProductResponse>>()
            .ProducesProblem(StatusCodes.Status404NotFound);
}
