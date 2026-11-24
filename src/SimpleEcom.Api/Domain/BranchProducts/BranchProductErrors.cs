using SimpleEcom.Shared.Results;

namespace SimpleEcom.Api.Domain.BranchProducts;

public static class BranchProductErrors
{
    public static readonly Error NegativePrice = Error.Validation(
        "BranchProduct.NegativePrice",
        "El precio en la sucursal no puede ser negativo.");
}
