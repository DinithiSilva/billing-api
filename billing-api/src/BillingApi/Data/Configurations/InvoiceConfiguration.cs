using BillingApi.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BillingApi.Data.Configurations;

public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> b)
    {
        b.ToTable("Invoices");
        b.Property(i => i.Amount).HasPrecision(18, 2);
        b.Property(i => i.Currency).HasMaxLength(3).IsFixedLength();
        b.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);

        b.HasOne(i => i.Subscription)
            .WithMany()
            .HasForeignKey(i => i.SubscriptionId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne<Customer>()                      // FK with no navigation property on Invoice
            .WithMany()
            .HasForeignKey(i => i.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        // The idempotency guarantee for the billing run: one invoice per subscription per month.
        // Even if two billing runs race each other, the database rejects the duplicate.
        b.HasIndex(i => new { i.SubscriptionId, i.PeriodStart }).IsUnique();

        b.HasIndex(i => i.CustomerId);
    }
}
