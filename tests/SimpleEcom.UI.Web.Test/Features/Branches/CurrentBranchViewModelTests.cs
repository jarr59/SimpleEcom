using System.Net;
using SimpleEcom.UI.Web.Features.Branches;

namespace SimpleEcom.UI.Web.Test.Features.Branches;

/// <summary>
/// Barra de sucursal. Las reglas de resolución (cookie, inactiva, única sucursal) son de <see cref="CurrentBranchProvider"/>
/// y se prueban a través de la barra, que es quien las muestra.
/// </summary>
public class CurrentBranchViewModelTests
{
    private const string ActiveBranches = "/api/branches?isActive=true";

    private readonly FakeApiHandler _api = new();

    private CurrentBranchViewModel Vm(Guid? selectedBranchId) =>
        new(new CurrentBranchProvider(_api.CreateBranchesClient(), () => selectedBranchId));

    [Fact]
    public async Task LoadAsync_WithSelectedBranch_ShowsItAndAllowsChanging()
    {
        var centro = FakeApiHandler.Branch(code: "CENTRO");
        var norte = FakeApiHandler.Branch(code: "NORTE");
        _api.On(HttpMethod.Get, ActiveBranches, HttpStatusCode.OK, new[] { centro, norte });
        var vm = Vm(norte.Id);

        await vm.LoadAsync();

        Assert.Equal(["GET " + ActiveBranches], _api.Requests);
        Assert.Equal(norte.Id, vm.Current?.Id);
        Assert.True(vm.IsVisible);
        Assert.True(vm.CanChange);
        Assert.False(vm.NeedsSelection);
    }

    [Fact]
    public async Task LoadAsync_WithoutSelectionAndSeveralBranches_AsksTheCustomerToChoose()
    {
        _api.On(HttpMethod.Get, ActiveBranches, HttpStatusCode.OK,
            new[] { FakeApiHandler.Branch(code: "A"), FakeApiHandler.Branch(code: "B") });
        var vm = Vm(null);

        await vm.LoadAsync();

        Assert.Null(vm.Current);
        Assert.True(vm.NeedsSelection);
    }

    [Fact]
    public async Task LoadAsync_WithOnlyOneActiveBranch_SelectsItWithoutAsking()
    {
        var unica = FakeApiHandler.Branch(code: "UNICA");
        _api.On(HttpMethod.Get, ActiveBranches, HttpStatusCode.OK, new[] { unica });
        var vm = Vm(null);

        await vm.LoadAsync();

        Assert.Equal(unica.Id, vm.Current?.Id);
        Assert.False(vm.NeedsSelection);
        Assert.False(vm.CanChange);
    }

    [Fact]
    public async Task LoadAsync_SelectedBranchNoLongerActive_IsTreatedAsNotChosen()
    {
        _api.On(HttpMethod.Get, ActiveBranches, HttpStatusCode.OK,
            new[] { FakeApiHandler.Branch(code: "A"), FakeApiHandler.Branch(code: "B") });
        var vm = Vm(Guid.NewGuid());

        await vm.LoadAsync();

        Assert.Null(vm.Current);
        Assert.True(vm.NeedsSelection);
    }

    [Fact]
    public async Task LoadAsync_IgnoresInactiveBranchesEvenIfTheApiReturnsThem()
    {
        var inactive = FakeApiHandler.Branch(code: "OFF", isActive: false);
        var active = FakeApiHandler.Branch(code: "ON");
        _api.On(HttpMethod.Get, ActiveBranches, HttpStatusCode.OK, new[] { inactive, active });
        var vm = Vm(inactive.Id);

        await vm.LoadAsync();

        Assert.Equal(active.Id, vm.Current?.Id);
        Assert.Single(vm.Branches);
    }

    [Fact]
    public async Task LoadAsync_WhenApiFails_HidesTheBar()
    {
        _api.On(HttpMethod.Get, ActiveBranches, _ =>
            FakeApiHandler.Problem(HttpStatusCode.InternalServerError, "Boom", "Algo falló."));
        var vm = Vm(Guid.NewGuid());

        await vm.LoadAsync();

        Assert.True(vm.IsLoaded);
        Assert.False(vm.IsVisible);
        Assert.False(vm.NeedsSelection);
    }

    [Fact]
    public async Task LoadAsync_WithoutActiveBranches_HidesTheBar()
    {
        _api.On(HttpMethod.Get, ActiveBranches, HttpStatusCode.OK, Array.Empty<object>());
        var vm = Vm(null);

        await vm.LoadAsync();

        Assert.False(vm.IsVisible);
        Assert.False(vm.NeedsSelection);
    }

    [Fact]
    public async Task Provider_IsResolvedOncePerRequest_ForTheBarAndThePage()
    {
        var centro = FakeApiHandler.Branch(code: "CENTRO");
        _api.On(HttpMethod.Get, ActiveBranches, HttpStatusCode.OK, new[] { centro });
        var provider = new CurrentBranchProvider(_api.CreateBranchesClient(), () => null);

        await new CurrentBranchViewModel(provider).LoadAsync();
        var current = await provider.GetCurrentAsync();

        Assert.Equal(centro.Id, current?.Id);
        Assert.Equal(1, _api.CountRequests(HttpMethod.Get, ActiveBranches));
    }

    [Fact]
    public async Task Provider_WhenApiFails_GivesNoBranch_SoThePageUsesBasePrices()
    {
        _api.On(HttpMethod.Get, ActiveBranches, _ =>
            FakeApiHandler.Problem(HttpStatusCode.InternalServerError, "Boom", "Algo falló."));

        var current = await new CurrentBranchProvider(_api.CreateBranchesClient(), () => Guid.NewGuid()).GetCurrentAsync();

        Assert.Null(current);
    }
}
