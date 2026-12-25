using System.ComponentModel.DataAnnotations;

namespace BillingApi.Contracts;

public record CreatePlanRequest(
    [Required, RegularExpression("^[A-Z0-9_]{2,50}$", ErrorMessage = "Code must be 2-50 uppercase letters, digits or underscores.")] string Code,
    [Required, StringLength(200, MinimumLength = 1)] string Name,
    [Range(typeof(decimal), "0", "1000000")] decimal MonthlyPrice,
    [Required, RegularExpression("^[A-Z]{3}$", ErrorMessage = "Currency must be a 3-letter ISO code, e.g. AUD.")] string Currency);

public record PlanResponse(int Id, string Code, string Name, decimal MonthlyPrice, string Currency, bool IsActive);
