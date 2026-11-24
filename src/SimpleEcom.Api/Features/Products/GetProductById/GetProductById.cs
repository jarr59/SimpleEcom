using SimpleEcom.Api.Common.Endpoints;
using SimpleEcom.Api.Common.Http;
using SimpleEcom.Api.Domain.BranchProducts;
using SimpleEcom.Api.Domain.Branches;
using SimpleEcom.Api.Domain.Products;
using SimpleEcom.Shared.Contracts.Products;
using SimpleEcom.Shared.Results;

namespace SimpleEcom.Api.Features.Products.GetProductById;

public sealed class GetProductByIdHandler(IProductRepository repository, IBranchProductRepository branchProducts)
{
    /// <param name="branchId">
    /// Ficha vista desde una sucursal: su precio e <c>IsListed</c>. Si la sucursal no lo vende se devuelve igualmente
    /// (la tienda muestra la ficha con un aviso), no un 404.
    /// </param>
    public async Task<Result<ProductResponse>> HandleAsync(Guid id, Guid? branchId = null, CancellationToken cancellationToken = default)
    {
        var productId = new ProductId(id);
        var product = await repository.GetByIdAsync(productId, cancellationToken);
        if (product is null)
        {
            return ProductErrors.NotFound(productId);
        }

        var settings = branchId is null
            ? null
            : await branchProducts.GetAsync(new BranchId(branchId.Value), productId, cancellationToken);

        return product.ToResponse(settings);
    }
}

public sealed class GetProductByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("products/{id:guid}", async (Guid id, Guid? branchId, GetProductByIdHandler handler, CancellationToken ct) =>
            {
                var result = await handler.HandleAsync(id, branchId, ct);
                return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem();
            })
            .WithName("GetProductById")
            .WithTags("Products")
            .Produces<ProductResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);
}
