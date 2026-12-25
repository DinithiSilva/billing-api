using BillingApi.Data;
using BillingApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace BillingApi.Services;

public class InvoiceService(BillingDbContext db, TimeProvider clock)
{
    public async Task<List<Invoice>> ListForCustomerAsync(int customerId, CancellationToken ct) =>
        await db.Invoices
            .AsNoTracking()                   
            .Where(i => i.CustomerId == customerId)
            .OrderByDescending(i => i.PeriodStart)
            .ToListAsync(ct);

    public async Task<Invoice> PayAsync(int invoiceId, CancellationToken ct)
    {
        var invoice = await db.Invoices.FirstOrDefaultAsync(i => i.Id == invoiceId, ct)
            ?? throw new NotFoundException($"Invoice {invoiceId} not found.");

        if (invoice.Status == InvoiceStatus.Paid)
            throw new ConflictException($"Invoice {invoiceId} is already paid.");

        // Day 1: we just record the payment. No payment gateway (out of scope).
        invoice.Status = InvoiceStatus.Paid;
        invoice.PaidAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        return invoice;
    }
}
