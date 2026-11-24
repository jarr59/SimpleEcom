using SimpleEcom.Shared.Contracts.Branches;
using SimpleEcom.Shared.Http;
using SimpleEcom.Shared.Results;

namespace SimpleEcom.UI.Web.Features.Branches;

/// <summary>Sucursales activas y la sucursal en la que compra el cliente.</summary>
/// <param name="Current">Null si hay varias sucursales y el cliente aún no ha elegido (se usan precios base).</param>
public sealed record BranchSelection(IReadOnlyList<BranchResponse> Branches, BranchResponse? Current);

/// <summary>
/// Resuelve una sola vez por petición (registro Scoped) en qué sucursal compra el cliente, para que la barra, los precios
/// y el surtido de la página coincidan y la Api se consulte una sola vez.
/// </summary>
/// <remarks>
/// Reglas: la sucursal de la cookie si sigue activa; si no, y solo hay una sucursal activa, esa; si no, ninguna.
/// </remarks>
public sealed class CurrentBranchProvider
{
    private readonly Func<CancellationToken, Task<Result<BranchSelection>>> _load;
    private Task<Result<BranchSelection>>? _selection;

    /// <param name="readSelectedId">Lee el Id guardado en la cookie (<see cref="BranchCookie.Read"/>).</param>
    public CurrentBranchProvider(BranchesApiClient api, Func<Guid?> readSelectedId)
        : this(ct => LoadAsync(api, readSelectedId(), ct))
    {
    }

    private CurrentBranchProvider(Func<CancellationToken, Task<Result<BranchSelection>>> load) => _load = load;

    /// <summary>Para tests: una sucursal actual fija (o ninguna) sin llamar a la Api.</summary>
    public static CurrentBranchProvider Fixed(BranchResponse? current) =>
        new(_ => Task.FromResult(Result.Success(new BranchSelection(current is null ? [] : [current], current))));

    public Task<Result<BranchSelection>> GetAsync(CancellationToken cancellationToken = default) =>
        _selection ??= _load(cancellationToken);

    /// <summary>Sucursal actual; null si no hay o si la Api de sucursales falla (la tienda sigue con precios base).</summary>
    public async Task<BranchResponse?> GetCurrentAsync(CancellationToken cancellationToken = default)
    {
        var selection = await GetAsync(cancellationToken);
        return selection.IsSuccess ? selection.Value.Current : null;
    }

    private static async Task<Result<BranchSelection>> LoadAsync(BranchesApiClient api, Guid? selectedId, CancellationToken cancellationToken)
    {
        var result = await api.GetBranchesAsync(isActive: true, cancellationToken: cancellationToken);
        if (result.IsFailure)
        {
            return Result.Failure<BranchSelection>(result.Error);
        }

        IReadOnlyList<BranchResponse> branches = [.. result.Value.Where(b => b.IsActive)];
        var current = branches.FirstOrDefault(b => b.Id == selectedId) ?? (branches.Count == 1 ? branches[0] : null);
        return new BranchSelection(branches, current);
    }
}
