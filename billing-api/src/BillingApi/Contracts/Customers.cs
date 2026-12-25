using System.ComponentModel.DataAnnotations;

namespace BillingApi.Contracts;

public record CreateCustomerRequest(
    [Required, StringLength(200, MinimumLength = 1)] string Name,
    [Required, EmailAddress, StringLength(320)] string Email);

public record CustomerResponse(int Id, string Name, string Email, DateTimeOffset CreatedAt);
