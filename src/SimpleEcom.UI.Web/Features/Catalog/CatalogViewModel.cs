using SimpleEcom.Shared.Contracts.Products;
using SimpleEcom.Shared.Http;
using SimpleEcom.UI.Web.Common;
using SimpleEcom.UI.Web.Features.Branches;

namespace SimpleEcom.UI.Web.Features.Catalog;

/// <summary>
/// Estado y lógica del catálogo: búsqueda, orden y filtro de disponibilidad. Solo muestra productos activos que vende
/// la sucursal del cliente, con sus precios (sin sucursal: todo el catálogo a precio base).
/// </summary>
public sealed class CatalogViewModel : ViewModelBase
{
    private readonly ProductsApiClient _api;
    private readonly CurrentBranchProvider _branch;

    public CatalogViewModel(ProductsApiClient api, CurrentBranchProvider branch)
    {
        _api = api;
        _branch = branch;
        Load = new AsyncOperation(Notify);
    }

    public string? Search { get; set; }

    /// <summary>Uno de los valores de <see cref="CatalogSort"/>.</summary>
    public string Sort { get; set; } = CatalogSort.Default;

    /// <summary>Oculta los productos agotados.</summary>
    public bool OnlyAvailable { get; set; }

    public AsyncOperation Load { get; }

    /// <summary>Null mientras no ha terminado la primera carga.</summary>
    public IReadOnlyList<ProductResponse>? Products { get; private set; }

    public string? ErrorMessage => Load.Error;

    public bool HasFilters => !string.IsNullOrWhiteSpace(Search) || OnlyAvailable;

    public string Title => string.IsNullOrWhiteSpace(Search) ? "Catálogo" : $"Resultados para «{Search.Trim()}»";

    public string? Summary => Products?.Count switch
    {
        null or 0 => null,
        1 => "1 producto",
        var n => $"{n} productos"
    };

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        if (Load.IsBusy)
        {
            return;
        }

        Sort = CatalogSort.Normalize(Sort);
        var branch = await _branch.GetCurrentAsync(cancellationToken);
        var result = await Load.RunAsync(() => _api.GetProductsAsync(Search, isActive: true, branch?.Id, cancellationToken));

        if (result.IsFailure)
        {
            Products = [];
        }
        else
        {
            // La Api ya filtra por activos y por surtido de la sucursal; se repite por seguridad.
            var visible = result.Value.Where(p => p.IsActive && p.IsListed && (!OnlyAvailable || p.Stock > 0));
            Products = [.. CatalogSort.Apply(visible, Sort)];
        }

        Notify();
    }
}
