namespace BillingApi.Domain;
public class Customer
{
    public int Id { get; set; }                      
    public required string Name { get; set; }        
    public required string Email { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public List<Subscription> Subscriptions { get; set; } = [];
}
