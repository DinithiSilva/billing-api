using System.ComponentModel.DataAnnotations;
using BillingApi.Domain;

namespace BillingApi.Contracts;

public record CreateSubscriptionRequest(
    [Range(1, int.MaxValue)] int CustomerId,
    [Range(1, int.MaxValue)] int PlanId,
    DateOnly? StartDate);   // optional: defaults to today (UTC)

public record ChangePlanRequest([Range(1, int.MaxValue)] int PlanId);

public record SubscriptionResponse(
    int Id, int CustomerId, int PlanId, string PlanCode,
    SubscriptionStatus Status, DateOnly StartDate, DateTimeOffset? CancelledAt);
