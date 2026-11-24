using SimpleEcom.Api.Domain.BranchProducts;
using SimpleEcom.Api.Domain.Products;
using SimpleEcom.Shared.Contracts.Products;

namespace SimpleEcom.Api.Features.Products;

internal static class ProductMappings
{
    /// <summary>Producto con su precio base.</summary>
    public static ProductResponse ToResponse(this Product product) => product.ToResponse(settings: null);

    /// <summary>Producto visto desde una sucursal: su precio en ella y si la sucursal lo vende (sin fila = sí, al precio base).</summary>
    public static ProductResponse ToResponse(this Product product, BranchProduct? settings) => new(
        product.Id.Value,
        product.Sku,
        product.Name,
        product.Description,
        BranchProduct.EffectivePrice(product, settings),
        product.Price.Currency,
        product.Stock,
        product.IsActive,
        settings?.IsListed ?? true);
}
