namespace SimpleEcom.Shared.Contracts.Branches;

/// <summary>Surtido y precio de un producto en una sucursal. IsListed = true y PriceOverride = null vuelve a los valores por defecto.</summary>
public sealed record UpdateBranchProductRequest(bool IsListed, decimal? PriceOverride);
