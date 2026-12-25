using BillingApi.Contracts;
using BillingApi.Data;
using BillingApi.Domain;
using BillingApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BillingApi.Controllers;

[ApiController]
[Route("customers")]
public class CustomersController(BillingDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<CustomerResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CustomerResponse>> Create(CreateCustomerRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Customers.AnyAsync(c => c.Email == email, ct))
            throw new ConflictException($"A customer with email {email} already exists.");

        var customer = new Customer { Name = request.Name.Trim(), Email = email, CreatedAt = clock.GetUtcNow() };
        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct);   // after this, customer.Id holds the generated identity value

        return CreatedAtAction(nameof(GetById), new { id = customer.Id }, customer.ToResponse());
    }

    [HttpGet]
    public async Task<IEnumerable<CustomerResponse>> List(CancellationToken ct) =>
        (await db.Customers.AsNoTracking().OrderBy(c => c.Id).ToListAsync(ct))
            .Select(c => c.ToResponse());

    [HttpGet("{id:int}")]
    [ProducesResponseType<CustomerResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerResponse>> GetById(int id, CancellationToken ct)
    {
        var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
        return customer is null ? NotFound() : customer.ToResponse();
    }
}
