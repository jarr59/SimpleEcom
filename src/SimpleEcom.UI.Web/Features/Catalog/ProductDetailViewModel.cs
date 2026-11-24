using SimpleEcom.Shared.Contracts.Branches;
using SimpleEcom.Shared.Contracts.Products;
using SimpleEcom.Shared.Http;
using SimpleEcom.Shared.Results;
using SimpleEcom.UI.Web.Common;
using SimpleEcom.UI.Web.Features.Branches;

namespace SimpleEcom.UI.Web.Features.Catalog;

/// <summary>Ficha de producto (con el precio de la sucursal del cliente) y sugerencias de otros productos.</summary>
public sealed class ProductDetailViewModel : ViewModelBase
{
    public const int MaxRelated = 4;

    private readonly ProductsApiClient _api;
    private readonly CurrentBranchProvider _branch;

    public ProductDetailViewModel(ProductsApiClient api, CurrentBranchProvider branch)
    {
        _api = api;
        _branch = branch;
        Load = new AsyncOperation(Notify);
        LoadRelated = new AsyncOperation(Notify);
    }

    public AsyncOperation Load { get; }

    /// <summary>Sugerencias: si fallan, la ficha se muestra igualmente sin ellas.</summary>
    public AsyncOperation LoadRelated { get; }

    public ProductResponse? Product { get; private set; }

    /// <summary>Sucursal en la que compra el cliente; null si no ha elegido (precio base).</summary>
    public BranchResponse? Branch { get; private set; }

    public IReadOnlyList<ProductResponse> Related { get; private set; } = [];

    /// <summary>El producto no existe o está desactivado: para el comprador es lo mismo.</summary>
    public bool IsNotFound { get; private set; }

    /// <summary>
    /// La sucursal del cliente no vende el producto. La ficha se muestra igualmente (200, indexable) con un aviso
    /// y sin poder comprar: otras sucursales sí lo venden.
    /// </summary>
    public bool IsUnavailableInBranch => Product is { IsListed: false };

    /// <summary>Error inesperado (p. ej. Api caída). Un "no encontrado" no es un error: se informa con <see cref="IsNotFound"/>.</summary>
    public string? ErrorMessage => IsNotFound ? null : Load.Error;

    public bool CanBuy => Product is { Stock: > 0, IsListed: true };

    public async Task LoadAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (Load.IsBusy)
        {
            return;
        }

        Product = null;
        Related = [];
        IsNotFound = false;

        Branch = await _branch.GetCurrentAsync(cancellationToken);
        var result = await Load.RunAsync(() => _api.GetProductAsync(id, Branch?.Id, cancellationToken));
        if (result.IsSuccess && result.Value.IsActive)
        {
            Product = result.Value;
        }
        else
        {
            IsNotFound = result.IsSuccess || result.Error.Type == ErrorType.NotFound;
        }

        Notify();

        if (Product is not null)
        {
            await LoadRelatedAsync(Product.Id, cancellationToken);
        }
    }

    private async Task LoadRelatedAsync(Guid currentId, CancellationToken cancellationToken)
    {
        var result = await LoadRelated.RunAsync(() =>
            _api.GetProductsAsync(isActive: true, branchId: Branch?.Id, cancellationToken: cancellationToken));
        if (result.IsSuccess)
        {
            Related = [.. result.Value
                .Where(p => p.IsActive && p.IsListed && p.Id != currentId)
                .OrderBy(p => p.Stock <= 0)
                .Take(MaxRelated)];
        }

        Notify();
    }
}
