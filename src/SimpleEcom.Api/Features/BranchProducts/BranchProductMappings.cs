using SimpleEcom.Api.Domain.BranchProducts;
using SimpleEcom.Api.Domain.Products;
using SimpleEcom.Shared.Contracts.Branches;

namespace SimpleEcom.Api.Features.BranchProducts;

internal static class BranchProductMappings
{
    /// <param name="settings">Excepción de la sucursal, o null si se vende al precio base.</param>
    public static BranchProductResponse ToBranchProductResponse(this Product product, BranchProduct? settings) => new(
        product.Id.Value,
        product.Sku,
        product.Name,
        product.Price.Amount,
        settings?.PriceOverride,
        BranchProduct.EffectivePrice(product, settings),
        product.Price.Currency,
        settings?.IsListed ?? true,
        product.IsActive);
}
