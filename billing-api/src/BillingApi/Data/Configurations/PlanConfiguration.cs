using BillingApi.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillingApi.Data.Configurations;

public class PlanConfiguration : IEntityTypeConfiguration<Plan>
{
    public void Configure(EntityTypeBuilder<Plan> b)
    {
        b.ToTable("Plans");
        b.Property(p => p.Code).HasMaxLength(50);
        b.Property(p => p.Name).HasMaxLength(200);
        b.Property(p => p.MonthlyPrice).HasPrecision(18, 2);   // like @Column(precision = 18, scale = 2)
        b.Property(p => p.Currency).HasMaxLength(3).IsFixedLength();
        b.HasIndex(p => p.Code).IsUnique();
    }
}
