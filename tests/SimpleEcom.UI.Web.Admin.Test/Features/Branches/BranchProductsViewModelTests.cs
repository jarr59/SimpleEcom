using System.Net;
using SimpleEcom.Shared.Contracts;
using SimpleEcom.Shared.Contracts.Branches;
using SimpleEcom.UI.Web.Admin.Features.Branches;

namespace SimpleEcom.UI.Web.Admin.Test.Features.Branches;

public class BranchProductsViewModelTests
{
    private readonly FakeApiHandler _api = new();
    private readonly BranchProductsViewModel _vm;
    private readonly BranchResponse _branch = FakeApiHandler.Branch(name: "Sucursal Norte");

    public BranchProductsViewModelTests() => _vm = new BranchProductsViewModel(_api.CreateBranchesClient());

    private static BranchProductResponse Row(
        string sku, decimal basePrice = 20m, decimal? priceOverride = null, bool isListed = true, Guid? productId = null) =>
        new(productId ?? Guid.NewGuid(), sku, $"Producto {sku}", basePrice, priceOverride, priceOverride ?? basePrice, Currency.USD, isListed, true);

    private string ProductsUrl => $"/api/branches/{_branch.Id}/products";

    private FakeApiHandler GivenBranchWith(params BranchProductResponse[] rows) =>
        _api.On(HttpMethod.Get, $"/api/branches/{_branch.Id}", HttpStatusCode.OK, _branch)
            .On(HttpMethod.Get, ProductsUrl, HttpStatusCode.OK, rows);

    [Fact]
    public async Task LoadAsync_ShowsTheBranchAndOneEditableRowPerProduct()
    {
        GivenBranchWith(Row("TAZA"), Row("GORRA", priceOverride: 15m));

        await _vm.LoadAsync(_branch.Id);

        Assert.Equal("Precios y surtido · Sucursal Norte", _vm.Title);
        Assert.Equal(["TAZA", "GORRA"], _vm.Rows!.Select(r => r.Saved.Sku));
        Assert.False(_vm.Rows![0].HasException);
        Assert.True(_vm.Rows![1].HasException);
        Assert.All(_vm.Rows!, r => Assert.False(r.IsDirty));
    }

    [Fact]
    public async Task LoadAsync_UnknownBranch_IsNotFoundWithoutAnErrorBanner()
    {
        var id = Guid.NewGuid();
        _api.On(HttpMethod.Get, $"/api/branches/{id}", _ =>
            FakeApiHandler.Problem(HttpStatusCode.NotFound, "Branch.NotFound", "No existe."));

        await _vm.LoadAsync(id);

        Assert.True(_vm.IsNotFound);
        Assert.Null(_vm.ErrorMessage);
    }

    [Fact]
    public async Task SaveAsync_SendsTheRowValuesAndAcceptsTheSavedState()
    {
        var productId = Guid.NewGuid();
        GivenBranchWith(Row("TAZA", productId: productId));
        var putUrl = $"/api/branches/{_branch.Id}/products/{productId}";
        _api.On(HttpMethod.Put, putUrl, HttpStatusCode.OK, Row("TAZA", priceOverride: 17.5m, isListed: false, productId: productId));
        await _vm.LoadAsync(_branch.Id);
        var row = _vm.Rows![0];

        row.PriceOverride = 17.5m;
        row.IsListed = false;
        Assert.True(row.IsDirty);
        await _vm.SaveAsync(row);

        Assert.Contains("PUT " + putUrl, _api.Requests);
        Assert.Equal("{\"isListed\":false,\"priceOverride\":17.5}", _api.LastBody);
        Assert.False(row.IsDirty);
        Assert.True(row.HasException);
        Assert.Equal("«Producto TAZA» guardado.", _vm.SuccessMessage);
        Assert.Null(_vm.BusyProductId);
    }

    [Fact]
    public async Task SaveAsync_NegativePrice_IsRejectedWithoutCallingTheApi()
    {
        GivenBranchWith(Row("TAZA"));
        await _vm.LoadAsync(_branch.Id);
        var row = _vm.Rows![0];

        row.PriceOverride = -1m;
        await _vm.SaveAsync(row);

        Assert.DoesNotContain(_api.Requests, r => r.StartsWith("PUT", StringComparison.Ordinal));
        Assert.Contains("no puede ser negativo", _vm.ErrorMessage);
        Assert.True(row.IsDirty);
    }

    [Fact]
    public async Task SaveAsync_WhenTheApiFails_KeepsTheEditsAndShowsTheError()
    {
        var productId = Guid.NewGuid();
        GivenBranchWith(Row("TAZA", productId: productId));
        _api.On(HttpMethod.Put, $"/api/branches/{_branch.Id}/products/{productId}", _ =>
            FakeApiHandler.Problem(HttpStatusCode.InternalServerError, "Boom", "Algo falló."));
        await _vm.LoadAsync(_branch.Id);
        var row = _vm.Rows![0];

        row.IsListed = false;
        await _vm.SaveAsync(row);

        Assert.Equal("Algo falló.", _vm.ErrorMessage);
        Assert.True(row.IsDirty);
        Assert.Null(_vm.SuccessMessage);
    }

    [Fact]
    public async Task ResetAsync_GoesBackToBasePriceAndListed()
    {
        var productId = Guid.NewGuid();
        GivenBranchWith(Row("TAZA", priceOverride: 9m, isListed: false, productId: productId));
        _api.On(HttpMethod.Put, $"/api/branches/{_branch.Id}/products/{productId}", HttpStatusCode.OK, Row("TAZA", productId: productId));
        await _vm.LoadAsync(_branch.Id);
        var row = _vm.Rows![0];

        await _vm.ResetAsync(row);

        Assert.Equal("{\"isListed\":true,\"priceOverride\":null}", _api.LastBody);
        Assert.False(row.HasException);
        Assert.True(row.IsListed);
        Assert.Null(row.PriceOverride);
    }

    [Fact]
    public async Task OnlyExceptions_ShowsRowsWithExceptionsOrPendingEdits()
    {
        GivenBranchWith(Row("A"), Row("B", isListed: false), Row("C"));
        await _vm.LoadAsync(_branch.Id);
        _vm.Rows!.Single(r => r.Saved.Sku == "C").PriceOverride = 5m;

        _vm.OnlyExceptions = true;

        Assert.Equal(["B", "C"], _vm.VisibleRows.Select(r => r.Saved.Sku));
    }

    [Fact]
    public async Task Discard_RestoresTheSavedValues()
    {
        GivenBranchWith(Row("A", priceOverride: 3m));
        await _vm.LoadAsync(_branch.Id);
        var row = _vm.Rows![0];

        row.PriceOverride = 99m;
        row.IsListed = false;
        row.Discard();

        Assert.False(row.IsDirty);
        Assert.Equal(3m, row.PriceOverride);
    }

    [Fact]
    public async Task SearchAsync_SendsTheTermAndDoesNotReloadTheBranch()
    {
        GivenBranchWith(Row("TAZA"));
        _api.On(HttpMethod.Get, $"{ProductsUrl}?search=taza", HttpStatusCode.OK, new[] { Row("TAZA") });
        await _vm.LoadAsync(_branch.Id);

        _vm.Search = " taza ";
        await _vm.SearchAsync();

        Assert.Equal(1, _api.CountRequests(HttpMethod.Get, $"/api/branches/{_branch.Id}"));
        Assert.Contains($"GET {ProductsUrl}?search=taza", _api.Requests);
    }
}
