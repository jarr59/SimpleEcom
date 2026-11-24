using SimpleEcom.Api.Domain.BranchProducts;
using SimpleEcom.Api.Domain.Branches;
using SimpleEcom.Api.Domain.Products;
using SimpleEcom.Shared.Contracts;

namespace SimpleEcom.Api.Test.Domain.BranchProducts;

public class BranchProductTests
{
    private static readonly BranchId Branch = BranchId.New();

    private static Product NewProduct(decimal price = 20m) =>
        Product.Create("SKU-1", "Camiseta", null, Money.Create(price, Currency.USD).Value, 5, TimeProvider.System).Value;

    [Fact]
    public void Create_RoundsThePriceToCents()
    {
        var result = BranchProduct.Create(Branch, ProductId.New(), isListed: true, priceOverride: 12.345m);

        Assert.True(result.IsSuccess);
        Assert.Equal(12.34m, result.Value.PriceOverride);
        Assert.False(result.Value.IsDefault);
    }

    [Fact]
    public void Create_NegativePrice_Fails()
    {
        var result = BranchProduct.Create(Branch, ProductId.New(), isListed: true, priceOverride: -1m);

        Assert.Equal("BranchProduct.NegativePrice", result.Error.Code);
    }

    [Theory]
    [InlineData(true, null, true)]
    [InlineData(false, null, false)]
    [InlineData(true, 10.0, false)]
    public void IsDefault_OnlyWhenListedAtTheBasePrice(bool isListed, double? price, bool expected)
    {
        var settings = BranchProduct.Create(Branch, ProductId.New(), isListed, (decimal?)price).Value;

        Assert.Equal(expected, settings.IsDefault);
    }

    [Fact]
    public void Update_NegativePrice_FailsAndKeepsPreviousValues()
    {
        var settings = BranchProduct.Create(Branch, ProductId.New(), isListed: false, priceOverride: 5m).Value;

        var result = settings.Update(isListed: true, priceOverride: -5m);

        Assert.True(result.IsFailure);
        Assert.False(settings.IsListed);
        Assert.Equal(5m, settings.PriceOverride);
    }

    [Fact]
    public void EffectivePrice_UsesTheOverrideOrFallsBackToTheBasePrice()
    {
        var product = NewProduct(price: 20m);
        var cheaper = BranchProduct.Create(Branch, product.Id, isListed: true, priceOverride: 15m).Value;
        var notListed = BranchProduct.Create(Branch, product.Id, isListed: false, priceOverride: null).Value;

        Assert.Equal(15m, BranchProduct.EffectivePrice(product, cheaper));
        Assert.Equal(20m, BranchProduct.EffectivePrice(product, notListed));
        Assert.Equal(20m, BranchProduct.EffectivePrice(product, settings: null));
    }
}
