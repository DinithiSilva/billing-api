namespace BillingApi.Domain;

public class Plan
{
    public int Id { get; set; }
    public required string Code { get; set; }        // e.g. "STARTER", unique
    public required string Name { get; set; }
    public decimal MonthlyPrice { get; set; }        // decimal is C#'s BigDecimal: use it for money, never double
    public required string Currency { get; set; }    // ISO 4217, e.g. "AUD"
    public bool IsActive { get; set; } = true;
}
