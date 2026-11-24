namespace SimpleEcom.Shared.Contracts.Branches;

/// <summary>Un producto visto desde una sucursal: si se vende allí y a qué precio.</summary>
/// <param name="BasePrice">Precio general del producto.</param>
/// <param name="PriceOverride">Precio especial en la sucursal; null = precio base.</param>
/// <param name="Price">Precio de venta en la sucursal (especial o base).</param>
/// <param name="IsListed">La sucursal vende el producto.</param>
/// <param name="IsActive">Estado del producto en el catálogo general.</param>
public sealed record BranchProductResponse(
    Guid ProductId,
    string Sku,
    string Name,
    decimal BasePrice,
    decimal? PriceOverride,
    decimal Price,
    Currency Currency,
    bool IsListed,
    bool IsActive);
