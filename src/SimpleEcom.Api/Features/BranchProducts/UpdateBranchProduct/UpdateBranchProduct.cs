using SimpleEcom.Api.Common.Endpoints;
using SimpleEcom.Api.Common.Http;
using SimpleEcom.Api.Domain.BranchProducts;
using SimpleEcom.Api.Domain.Branches;
using SimpleEcom.Api.Domain.Products;
using SimpleEcom.Shared.Contracts.Branches;
using SimpleEcom.Shared.Results;

namespace SimpleEcom.Api.Features.BranchProducts.UpdateBranchProduct;

/// <summary>
/// Fija si una sucursal vende un producto y a qué precio. Crea, actualiza o elimina la excepción:
/// volver a "se vende al precio base" borra la fila, porque es el comportamiento por defecto.
/// </summary>
public sealed class UpdateBranchProductHandler(
    IBranchRepository branches,
    IProductRepository products,
    IBranchProductRepository branchProducts)
{
    public async Task<Result<BranchProductResponse>> HandleAsync(
        Guid branchId,
        Guid productId,
        UpdateBranchProductRequest request,
        CancellationToken cancellationToken = default)
    {
        var bId = new BranchId(branchId);
        if (await branches.GetByIdAsync(bId, cancellationToken) is null)
        {
            return BranchErrors.NotFound(bId);
        }

        var pId = new ProductId(productId);
        var product = await products.GetByIdAsync(pId, cancellationToken);
        if (product is null)
        {
            return ProductErrors.NotFound(pId);
        }

        var existing = await branchProducts.GetAsync(bId, pId, cancellationToken);
        BranchProduct? settings;

        if (existing is null)
        {
            var created = BranchProduct.Create(bId, pId, request.IsListed, request.PriceOverride);
            if (created.IsFailure)
            {
                return created.Error;
            }

            settings = created.Value;
            if (!settings.IsDefault)
            {
                await branchProducts.AddAsync(settings, cancellationToken);
            }
        }
        else
        {
            var update = existing.Update(request.IsListed, request.PriceOverride);
            if (update.IsFailure)
            {
                return update.Error;
            }

            settings = existing;
            if (settings.IsDefault)
            {
                await branchProducts.RemoveAsync(settings, cancellationToken);
            }
            else
            {
                await branchProducts.UpdateAsync(settings, cancellationToken);
            }
        }

        return product.ToBranchProductResponse(settings.IsDefault ? null : settings);
    }
}

public sealed class UpdateBranchProductEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("branches/{branchId:guid}/products/{productId:guid}",
                async (Guid branchId, Guid productId, UpdateBranchProductRequest request, UpdateBranchProductHandler handler, CancellationToken ct) =>
                {
                    var result = await handler.HandleAsync(branchId, productId, request, ct);
                    return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem();
                })
            .WithName("UpdateBranchProduct")
            .WithTags("BranchProducts")
            .Produces<BranchProductResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);
}
