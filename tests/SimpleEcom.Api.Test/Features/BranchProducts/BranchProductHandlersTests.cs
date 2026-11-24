using SimpleEcom.Api.Features.BranchProducts.GetBranchProducts;
using SimpleEcom.Api.Features.BranchProducts.UpdateBranchProduct;
using SimpleEcom.Api.Features.Branches.CreateBranch;
using SimpleEcom.Api.Features.Products.CreateProduct;
using SimpleEcom.Api.Features.Products.GetProductById;
using SimpleEcom.Api.Features.Products.GetProducts;
using SimpleEcom.Api.Infrastructure.Persistence;
using SimpleEcom.Shared.Contracts;
using SimpleEcom.Shared.Contracts.Branches;
using SimpleEcom.Shared.Contracts.Products;
using SimpleEcom.Shared.Results;

namespace SimpleEcom.Api.Test.Features.BranchProducts;

public class BranchProductHandlersTests
{
    private readonly InMemoryBranchRepository _branches = new();
    private readonly InMemoryProductRepository _products = new();
    private readonly InMemoryBranchProductRepository _settings = new();

    private UpdateBranchProductHandler Update => new(_branches, _products, _settings);
    private GetProductsHandler Catalog => new(_products, _settings);

    private async Task<BranchResponse> BranchAsync(string code) =>
        (await new CreateBranchHandler(_branches, TimeProvider.System)
            .HandleAsync(new CreateBranchRequest(code, $"Sucursal {code}", "Calle 1", null, true, true))).Value;

    private async Task<ProductResponse> ProductAsync(string sku, decimal price = 20m) =>
        (await new CreateProductHandler(_products, TimeProvider.System)
            .HandleAsync(new CreateProductRequest(sku, $"Producto {sku}", null, price, Currency.USD, 5))).Value;

    [Fact]
    public async Task Update_PriceOverride_ChangesThePriceOnlyInThatBranch()
    {
        var centro = await BranchAsync("CENTRO");
        var norte = await BranchAsync("NORTE");
        var taza = await ProductAsync("TAZA", price: 20m);

        var result = await Update.HandleAsync(centro.Id, taza.Id, new UpdateBranchProductRequest(true, 15m));

        Assert.True(result.IsSuccess);
        Assert.Equal(20m, result.Value.BasePrice);
        Assert.Equal(15m, result.Value.PriceOverride);
        Assert.Equal(15m, result.Value.Price);
        Assert.Equal(15m, Assert.Single(await Catalog.HandleAsync(branchId: centro.Id)).Price);
        Assert.Equal(20m, Assert.Single(await Catalog.HandleAsync(branchId: norte.Id)).Price);
        Assert.Equal(20m, Assert.Single(await Catalog.HandleAsync()).Price);
    }

    [Fact]
    public async Task Update_NotListed_HidesItFromThatBranchCatalogButNotFromItsProductPage()
    {
        var centro = await BranchAsync("CENTRO");
        var taza = await ProductAsync("TAZA");
        await ProductAsync("GORRA");

        await Update.HandleAsync(centro.Id, taza.Id, new UpdateBranchProductRequest(false, null));

        Assert.Equal(["GORRA"], (await Catalog.HandleAsync(branchId: centro.Id)).Select(p => p.Sku));
        Assert.Equal(2, (await Catalog.HandleAsync()).Count);

        var detail = await new GetProductByIdHandler(_products, _settings).HandleAsync(taza.Id, centro.Id);
        Assert.True(detail.IsSuccess);
        Assert.False(detail.Value.IsListed);
    }

    [Fact]
    public async Task Update_BackToDefaults_RemovesTheException()
    {
        var centro = await BranchAsync("CENTRO");
        var taza = await ProductAsync("TAZA");
        await Update.HandleAsync(centro.Id, taza.Id, new UpdateBranchProductRequest(false, 9m));
        Assert.Equal(1, _settings.Count);

        var result = await Update.HandleAsync(centro.Id, taza.Id, new UpdateBranchProductRequest(true, null));

        Assert.True(result.Value.IsListed);
        Assert.Null(result.Value.PriceOverride);
        Assert.Equal(0, _settings.Count);
    }

    [Fact]
    public async Task Update_DefaultsWithoutException_DoesNotCreateARow()
    {
        var centro = await BranchAsync("CENTRO");
        var taza = await ProductAsync("TAZA");

        var result = await Update.HandleAsync(centro.Id, taza.Id, new UpdateBranchProductRequest(true, null));

        Assert.True(result.IsSuccess);
        Assert.Equal(0, _settings.Count);
    }

    [Fact]
    public async Task Update_NegativePrice_ReturnsValidationAndDoesNotPersist()
    {
        var centro = await BranchAsync("CENTRO");
        var taza = await ProductAsync("TAZA");

        var result = await Update.HandleAsync(centro.Id, taza.Id, new UpdateBranchProductRequest(true, -1m));

        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal(0, _settings.Count);
    }

    [Fact]
    public async Task Update_UnknownBranchOrProduct_ReturnsNotFound()
    {
        var centro = await BranchAsync("CENTRO");
        var taza = await ProductAsync("TAZA");
        var request = new UpdateBranchProductRequest(false, null);

        Assert.Equal("Branch.NotFound", (await Update.HandleAsync(Guid.NewGuid(), taza.Id, request)).Error.Code);
        Assert.Equal("Product.NotFound", (await Update.HandleAsync(centro.Id, Guid.NewGuid(), request)).Error.Code);
    }

    [Fact]
    public async Task GetBranchProducts_ListsEveryProductWithItsBranchSettingsAndFiltersBySearch()
    {
        var centro = await BranchAsync("CENTRO");
        var taza = await ProductAsync("TAZA", price: 20m);
        await ProductAsync("GORRA", price: 30m);
        await Update.HandleAsync(centro.Id, taza.Id, new UpdateBranchProductRequest(false, 18m));
        var handler = new GetBranchProductsHandler(_branches, _products, _settings);

        var all = (await handler.HandleAsync(centro.Id)).Value;
        var searched = (await handler.HandleAsync(centro.Id, search: "gor")).Value;

        Assert.Equal(["GORRA", "TAZA"], all.Select(p => p.Sku));
        var tazaRow = all.Single(p => p.Sku == "TAZA");
        Assert.False(tazaRow.IsListed);
        Assert.Equal(18m, tazaRow.Price);
        var gorraRow = all.Single(p => p.Sku == "GORRA");
        Assert.True(gorraRow.IsListed);
        Assert.Null(gorraRow.PriceOverride);
        Assert.Equal(30m, gorraRow.Price);
        Assert.Equal(["GORRA"], searched.Select(p => p.Sku));
    }

    [Fact]
    public async Task GetBranchProducts_UnknownBranch_ReturnsNotFound()
    {
        var result = await new GetBranchProductsHandler(_branches, _products, _settings).HandleAsync(Guid.NewGuid());

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }
}
