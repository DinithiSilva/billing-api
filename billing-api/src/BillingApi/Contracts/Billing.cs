using System.ComponentModel.DataAnnotations;
using BillingApi.Domain;

namespace BillingApi.Contracts;

public record RunBillingRequest(
    [Range(2000, 2100)] int Year,
    [Range(1, 12)] int Month);

public record BillingRunResponse(
    DateOnly PeriodStart, DateOnly PeriodEnd, int InvoicesCreated, int AlreadyInvoiced);

public record InvoiceResponse(
    int Id, int SubscriptionId, int CustomerId,
    DateOnly PeriodStart, DateOnly PeriodEnd,
    decimal Amount, string Currency, InvoiceStatus Status,
    DateTimeOffset IssuedAt, DateTimeOffset? PaidAt);
