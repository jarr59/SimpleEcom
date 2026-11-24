namespace SimpleEcom.Api.Domain.BranchProducts;

public readonly record struct BranchProductId(Guid Value)
{
    public static BranchProductId New() => new(Guid.CreateVersion7());
}
