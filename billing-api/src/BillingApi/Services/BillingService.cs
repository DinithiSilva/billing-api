using BillingApi.Data;
using BillingApi.Domain;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BillingApi.Services;

public class BillingService(BillingDbContext db, TimeProvider clock, ILogger<BillingService> logger)
{
    // Issues one invoice per active subscription for the given month.
    // Safe to call repeatedly: subscriptions already invoiced for the month are skipped,
    // and the unique index on (SubscriptionId, PeriodStart) stops duplicates if two runs overlap.
    public async Task<(DateOnly PeriodStart, DateOnly PeriodEnd, int Created, int Skipped)> RunAsync(
        int year, int month, CancellationToken ct)
    {
        var periodStart = new DateOnly(year, month, 1);
        var periodEnd = periodStart.AddMonths(1).AddDays(-1);

        // LINQ query -> translated to SQL by EF (think JPQL / Criteria API, but type-checked).
        var billable = await db.Subscriptions
            .Include(s => s.Plan)
            .Where(s => s.Status == SubscriptionStatus.Active && s.StartDate <= periodEnd)
            .ToListAsync(ct);

        var alreadyInvoiced = await db.Invoices
            .Where(i => i.PeriodStart == periodStart)
            .Select(i => i.SubscriptionId)
            .ToHashSetAsync(ct);

        var now = clock.GetUtcNow();
        var toCreate = billable
            .Where(s => !alreadyInvoiced.Contains(s.Id))
            .Select(s => new Invoice
            {
                SubscriptionId = s.Id,
                CustomerId = s.CustomerId,
                PeriodStart = periodStart,
                PeriodEnd = periodEnd,
                Amount = s.Plan.MonthlyPrice,
                Currency = s.Plan.Currency,
                IssuedAt = now,
            })
            .ToList();

        db.Invoices.AddRange(toCreate);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            // Another billing run for the same month inserted first. Nothing is half-written,
            // because SaveChanges wraps all inserts in one transaction.
            throw new ConflictException(
                $"A billing run for {periodStart:yyyy-MM} is already in progress. Retry to pick up any remaining subscriptions.");
        }

        logger.LogInformation(
            "Billing run {Period}: created {Created} invoices, skipped {Skipped} already invoiced",
            periodStart.ToString("yyyy-MM"), toCreate.Count, billable.Count - toCreate.Count);

        return (periodStart, periodEnd, toCreate.Count, billable.Count - toCreate.Count);
    }

    // SQL Server error 2601 = duplicate key in unique index, 2627 = unique constraint violation.
    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is SqlException { Number: 2601 or 2627 };
}
