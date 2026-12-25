namespace BillingApi.Domain;

public enum InvoiceStatus
{
    Issued = 1,
    Paid = 2
}

public class Invoice
{
    public int Id { get; set; }

    public int SubscriptionId { get; set; }
    public Subscription Subscription { get; set; } = null!;

    // Copied from the subscription so invoices can be queried by customer without a join,
    // and so the invoice keeps its facts even if the subscription changes later.
    public int CustomerId { get; set; }

    public DateOnly PeriodStart { get; set; }        // first day of the billed month
    public DateOnly PeriodEnd { get; set; }          // last day of the billed month
    public decimal Amount { get; set; }
    public required string Currency { get; set; }
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Issued;
    public DateTimeOffset IssuedAt { get; set; }
    public DateTimeOffset? PaidAt { get; set; }
}
