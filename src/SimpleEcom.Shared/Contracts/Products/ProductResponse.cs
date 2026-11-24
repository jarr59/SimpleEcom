namespace SimpleEcom.Shared.Contracts.Products;

/// <param name="Price">
/// Precio base, o el precio en la sucursal cuando la petición indica <c>branchId</c>.
/// </param>
/// <param name="IsListed">
/// Si la sucursal pedida vende el producto. Siempre true sin <c>branchId</c>.
/// </param>
public sealed record ProductResponse(
    Guid Id,
    string Sku,
    string Name,
    string? Description,
    decimal Price,
    Currency Currency,
    int Stock,
    bool IsActive,
    bool IsListed = true);
