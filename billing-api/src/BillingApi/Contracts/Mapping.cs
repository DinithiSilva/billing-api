using BillingApi.Domain;

namespace BillingApi.Contracts;

public static class Mapping
{
    public static CustomerResponse ToResponse(this Customer c) =>
        new(c.Id, c.Name, c.Email, c.CreatedAt);

    public static PlanResponse ToResponse(this Plan p) =>
        new(p.Id, p.Code, p.Name, p.MonthlyPrice, p.Currency, p.IsActive);

    public static SubscriptionResponse ToResponse(this Subscription s) =>
        new(s.Id, s.CustomerId, s.PlanId, s.Plan.Code, s.Status, s.StartDate, s.CancelledAt);

    public static InvoiceResponse ToResponse(this Invoice i) =>
        new(i.Id, i.SubscriptionId, i.CustomerId, i.PeriodStart, i.PeriodEnd,
            i.Amount, i.Currency, i.Status, i.IssuedAt, i.PaidAt);
}
