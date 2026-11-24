using SimpleEcom.Api.Domain.Branches;
using SimpleEcom.Api.Domain.Products;
using SimpleEcom.Shared.Domain;
using SimpleEcom.Shared.Results;

namespace SimpleEcom.Api.Domain.BranchProducts;

/// <summary>
/// Excepción del surtido de una sucursal para un producto: no se vende allí y/o tiene otro precio.
/// </summary>
/// <remarks>
/// El surtido es "opt-out": sin fila, la sucursal vende el producto al precio base (<see cref="Product.Price"/>).
/// Solo se guardan las excepciones; una fila que vuelve a los valores por defecto se elimina (<see cref="IsDefault"/>).
/// El precio especial va en la moneda del producto (hoy solo USD).
/// </remarks>
public sealed class BranchProduct : AggregateRoot<BranchProductId>
{
    private BranchProduct(BranchProductId id, BranchId branchId, ProductId productId, bool isListed, decimal? priceOverride)
        : base(id)
    {
        BranchId = branchId;
        ProductId = productId;
        IsListed = isListed;
        PriceOverride = priceOverride;
    }

    /// <summary>Constructor para EF Core; no usar desde código de aplicación.</summary>
    private BranchProduct() : base(default)
    {
    }

    public BranchId BranchId { get; private set; }
    public ProductId ProductId { get; private set; }

    /// <summary>La sucursal vende el producto. Falso = no aparece en su catálogo ni se puede comprar en ella.</summary>
    public bool IsListed { get; private set; }

    /// <summary>Precio en esta sucursal; null = precio base del producto.</summary>
    public decimal? PriceOverride { get; private set; }

    /// <summary>Sin excepciones: equivale a no tener fila.</summary>
    public bool IsDefault => IsListed && PriceOverride is null;

    public static Result<BranchProduct> Create(BranchId branchId, ProductId productId, bool isListed, decimal? priceOverride)
    {
        var price = NormalizePrice(priceOverride);
        if (price.IsFailure)
        {
            return price.Error;
        }

        return new BranchProduct(BranchProductId.New(), branchId, productId, isListed, price.Value);
    }

    public Result Update(bool isListed, decimal? priceOverride)
    {
        var price = NormalizePrice(priceOverride);
        if (price.IsFailure)
        {
            return Result.Failure(price.Error);
        }

        IsListed = isListed;
        PriceOverride = price.Value;
        return Result.Success();
    }

    /// <summary>Precio de venta en la sucursal: el especial si lo hay, si no el base.</summary>
    public static decimal EffectivePrice(Product product, BranchProduct? settings) =>
        settings?.PriceOverride ?? product.Price.Amount;

    private static Result<decimal?> NormalizePrice(decimal? price) => price switch
    {
        null => Result.Success<decimal?>(null),
        < 0 => Result.Failure<decimal?>(BranchProductErrors.NegativePrice),
        var value => Result.Success<decimal?>(decimal.Round(value.Value, 2))
    };
}
