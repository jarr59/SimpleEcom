using SimpleEcom.Shared.Contracts.Products;
using SimpleEcom.Shared.Http;
using SimpleEcom.UI.Web.Common;
using SimpleEcom.UI.Web.Features.Branches;

namespace SimpleEcom.UI.Web.Features.Catalog;

/// <summary>Selección de productos para la portada: activos, con stock y que vende la sucursal del cliente.</summary>
public sealed class FeaturedProductsViewModel : ViewModelBase
{
    public const int MaxItems = 4;

    private readonly ProductsApiClient _api;
    private readonly CurrentBranchProvider _branch;

    public FeaturedProductsViewModel(ProductsApiClient api, CurrentBranchProvider branch)
    {
        _api = api;
        _branch = branch;
        Load = new AsyncOperation(Notify);
    }

    public AsyncOperation Load { get; }

    /// <summary>Null mientras no ha terminado la carga.</summary>
    public IReadOnlyList<ProductResponse>? Products { get; private set; }

    public string? ErrorMessage => Load.Error;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        if (Load.IsBusy)
        {
            return;
        }

        var branch = await _branch.GetCurrentAsync(cancellationToken);
        var result = await Load.RunAsync(() => _api.GetProductsAsync(isActive: true, branchId: branch?.Id, cancellationToken: cancellationToken));
        Products = result.IsSuccess
            ? [.. result.Value.Where(p => p.IsActive && p.IsListed && p.Stock > 0).Take(MaxItems)]
            : [];
        Notify();
    }
}
