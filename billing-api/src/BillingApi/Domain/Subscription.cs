namespace BillingApi.Domain;

public enum SubscriptionStatus
{
    Active = 1,
    Cancelled = 2
}

public class Subscription
{
    public int Id { get; set; }

    public int CustomerId { get; set; }           
    public Customer Customer { get; set; } = null!; 

    public int PlanId { get; set; }
    public Plan Plan { get; set; } = null!;

    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;
    public DateOnly StartDate { get; set; }      
    public DateTimeOffset? CancelledAt { get; set; } 

    public bool IsActive => Status == SubscriptionStatus.Active; // computed, not stored (EF ignores get-only properties)
}
