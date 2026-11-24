using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SimpleEcom.Api.Domain.BranchProducts;
using SimpleEcom.Api.Domain.Branches;
using SimpleEcom.Api.Domain.Products;

namespace SimpleEcom.Api.Infrastructure.Persistence.Configurations;

internal sealed class BranchProductConfiguration : IEntityTypeConfiguration<BranchProduct>
{
    public void Configure(EntityTypeBuilder<BranchProduct> builder)
    {
        builder.ToTable("BranchProducts");

        builder.HasKey(bp => bp.Id);
        builder.Property(bp => bp.Id)
            .HasConversion(id => id.Value, value => new BranchProductId(value))
            .ValueGeneratedNever();

        builder.Property(bp => bp.BranchId)
            .HasConversion(id => id.Value, value => new BranchId(value))
            .IsRequired();

        builder.Property(bp => bp.ProductId)
            .HasConversion(id => id.Value, value => new ProductId(value))
            .IsRequired();

        // Una sola excepción por sucursal y producto.
        builder.HasIndex(bp => new { bp.BranchId, bp.ProductId }).IsUnique();

        builder.Property(bp => bp.IsListed).IsRequired();
        builder.Property(bp => bp.PriceOverride).HasPrecision(18, 2);

        // Las excepciones no tienen sentido sin su sucursal o su producto: se borran con ellos.
        builder.HasOne<Branch>().WithMany().HasForeignKey(bp => bp.BranchId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Product>().WithMany().HasForeignKey(bp => bp.ProductId).OnDelete(DeleteBehavior.Cascade);

        builder.Ignore(bp => bp.IsDefault);
        builder.Ignore(bp => bp.DomainEvents);
    }
}
