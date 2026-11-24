using SimpleEcom.Shared.Contracts.Branches;
using SimpleEcom.Shared.Http;
using SimpleEcom.Shared.Results;
using SimpleEcom.UI.Web.Admin.Common;

namespace SimpleEcom.UI.Web.Admin.Features.Branches;

/// <summary>Fila editable del surtido: valores guardados + valores en edición.</summary>
public sealed class BranchProductRow(BranchProductResponse saved)
{
    public BranchProductResponse Saved { get; private set; } = saved;

    /// <summary>La sucursal vende el producto (en edición).</summary>
    public bool IsListed { get; set; } = saved.IsListed;

    /// <summary>Precio especial en edición; null = precio base.</summary>
    public decimal? PriceOverride { get; set; } = saved.PriceOverride;

    public bool IsDirty => IsListed != Saved.IsListed || PriceOverride != Saved.PriceOverride;

    /// <summary>Lo guardado difiere del comportamiento por defecto (se vende al precio base).</summary>
    public bool HasException => !Saved.IsListed || Saved.PriceOverride is not null;

    public void Discard()
    {
        IsListed = Saved.IsListed;
        PriceOverride = Saved.PriceOverride;
    }

    internal void Accept(BranchProductResponse saved)
    {
        Saved = saved;
        Discard();
    }
}

/// <summary>
/// Precios y surtido de una sucursal: qué productos vende y a qué precio. Por defecto se vende todo al precio base;
/// aquí se guardan solo las excepciones, fila a fila.
/// </summary>
public sealed class BranchProductsViewModel : ViewModelBase
{
    private readonly BranchesApiClient _api;

    public BranchProductsViewModel(BranchesApiClient api)
    {
        _api = api;
        Load = new AsyncOperation(Notify);
        RowAction = new AsyncOperation(Notify);
    }

    public Guid BranchId { get; private set; }

    public BranchResponse? Branch { get; private set; }

    /// <summary>Null mientras no ha terminado la primera carga.</summary>
    public List<BranchProductRow>? Rows { get; private set; }

    public string? Search { get; set; }

    /// <summary>Muestra solo los productos con precio especial o que no se venden en la sucursal.</summary>
    public bool OnlyExceptions { get; set; }

    public IEnumerable<BranchProductRow> VisibleRows =>
        (Rows ?? []).Where(r => !OnlyExceptions || r.HasException || r.IsDirty);

    public AsyncOperation Load { get; }
    public AsyncOperation RowAction { get; }

    public Guid? BusyProductId { get; private set; }

    public bool IsNotFound { get; private set; }

    public string? SuccessMessage { get; private set; }

    /// <summary>Precio no válido en una fila (se valida antes de llamar a la Api).</summary>
    public string? ValidationMessage { get; private set; }

    public string? ErrorMessage => ValidationMessage ?? (IsNotFound ? null : Load.Error ?? RowAction.Error);

    public bool IsAnyBusy => Load.IsBusy || RowAction.IsBusy;

    public bool IsRowBusy(Guid productId) => RowAction.IsBusy && BusyProductId == productId;

    public string Title => Branch is null ? "Precios y surtido" : $"Precios y surtido · {Branch.Name}";

    public async Task LoadAsync(Guid branchId)
    {
        if (Load.IsBusy)
        {
            return;
        }

        BranchId = branchId;
        IsNotFound = false;

        if (Branch?.Id != branchId)
        {
            var branch = await Load.RunAsync(() => _api.GetBranchAsync(branchId));
            if (branch.IsFailure)
            {
                IsNotFound = branch.Error.Type == ErrorType.NotFound;
                Rows = [];
                Notify();
                return;
            }

            Branch = branch.Value;
        }

        var result = await Load.RunAsync(() => _api.GetBranchProductsAsync(branchId, Search));
        Rows = result.IsSuccess ? [.. result.Value.Select(p => new BranchProductRow(p))] : [];
        Notify();
    }

    /// <summary>Vuelve a buscar con el texto actual, sin recargar la sucursal.</summary>
    public Task SearchAsync() => LoadAsync(BranchId);

    public void DismissMessages()
    {
        SuccessMessage = null;
        ValidationMessage = null;
        Load.ClearError();
        RowAction.ClearError();
        Notify();
    }

    public Task SaveAsync(BranchProductRow row) => SaveAsync(row, row.IsListed, row.PriceOverride);

    /// <summary>Vuelve a los valores por defecto: se vende al precio base.</summary>
    public Task ResetAsync(BranchProductRow row) => SaveAsync(row, isListed: true, priceOverride: null);

    private async Task SaveAsync(BranchProductRow row, bool isListed, decimal? priceOverride)
    {
        if (IsAnyBusy)
        {
            return;
        }

        SuccessMessage = null;
        ValidationMessage = null;

        if (priceOverride < 0)
        {
            ValidationMessage = $"El precio de «{row.Saved.Name}» no puede ser negativo.";
            Notify();
            return;
        }

        BusyProductId = row.Saved.ProductId;
        try
        {
            var result = await RowAction.RunAsync(() =>
                _api.UpdateBranchProductAsync(BranchId, row.Saved.ProductId, new UpdateBranchProductRequest(isListed, priceOverride)));

            if (result.IsSuccess)
            {
                row.Accept(result.Value);
                SuccessMessage = $"«{row.Saved.Name}» guardado.";
            }
        }
        finally
        {
            BusyProductId = null;
            Notify();
        }
    }
}
