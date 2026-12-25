using BillingApi.Data;
using BillingApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace BillingApi.Services;

public class SubscriptionService(BillingDbContext db, TimeProvider clock)
{
    public async Task<Subscription> CreateAsync(int customerId, int planId, DateOnly? startDate, CancellationToken ct)
    {
        if (!await db.Customers.AnyAsync(c => c.Id == customerId, ct))
            throw new BusinessRuleException($"Customer {customerId} does not exist.");

        var plan = await db.Plans.FirstOrDefaultAsync(p => p.Id == planId, ct)
            ?? throw new BusinessRuleException($"Plan {planId} does not exist.");
        if (!plan.IsActive)
            throw new BusinessRuleException($"Plan {plan.Code} is not available for new subscriptions.");

        var subscription = new Subscription
        {
            CustomerId = customerId,
            PlanId = planId,
            Plan = plan,
            StartDate = startDate ?? DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime),
        };

        db.Subscriptions.Add(subscription);  
        await db.SaveChangesAsync(ct);     
        return subscription;
    }

    public async Task<Subscription> CancelAsync(int subscriptionId, CancellationToken ct)
    {
        var subscription = await LoadAsync(subscriptionId, ct);
        if (!subscription.IsActive)
            throw new ConflictException($"Subscription {subscriptionId} is already cancelled.");

        subscription.Status = SubscriptionStatus.Cancelled;
        subscription.CancelledAt = clock.GetUtcNow();

        await db.SaveChangesAsync(ct);
        return subscription;
    }

    public async Task<Subscription> ChangePlanAsync(int subscriptionId, int newPlanId, CancellationToken ct)
    {
        var subscription = await LoadAsync(subscriptionId, ct);
        if (!subscription.IsActive)
            throw new ConflictException($"Subscription {subscriptionId} is cancelled and cannot change plan.");
        if (subscription.PlanId == newPlanId)
            throw new ConflictException($"Subscription {subscriptionId} is already on plan {newPlanId}.");

        var newPlan = await db.Plans.FirstOrDefaultAsync(p => p.Id == newPlanId, ct)
            ?? throw new BusinessRuleException($"Plan {newPlanId} does not exist.");
        if (!newPlan.IsActive)
            throw new BusinessRuleException($"Plan {newPlan.Code} is not available.");

        // Day 1 rule: the change applies from the next billing run. Proration comes on Day 2.
        subscription.PlanId = newPlan.Id;
        subscription.Plan = newPlan;
        await db.SaveChangesAsync(ct);
        return subscription;
    }

    private async Task<Subscription> LoadAsync(int id, CancellationToken ct) =>
        await db.Subscriptions
            .Include(s => s.Plan)           
            .FirstOrDefaultAsync(s => s.Id == id, ct)
        ?? throw new NotFoundException($"Subscription {id} not found.");
}
