using BillingApi.Contracts;
using BillingApi.Data;
using BillingApi.Domain;
using BillingApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BillingApi.Controllers;

[ApiController]
[Route("plans")]
public class PlansController(BillingDbContext db) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<PlanResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PlanResponse>> Create(CreatePlanRequest request, CancellationToken ct)
    {
        if (await db.Plans.AnyAsync(p => p.Code == request.Code, ct))
            throw new ConflictException($"A plan with code {request.Code} already exists.");

        var plan = new Plan
        {
            Code = request.Code,
            Name = request.Name.Trim(),
            MonthlyPrice = request.MonthlyPrice,
            Currency = request.Currency,
        };
        db.Plans.Add(plan);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = plan.Id }, plan.ToResponse());
    }

    [HttpGet]
    public async Task<IEnumerable<PlanResponse>> List(CancellationToken ct) =>
        (await db.Plans.AsNoTracking().OrderBy(p => p.Id).ToListAsync(ct))
            .Select(p => p.ToResponse());

    [HttpGet("{id:int}")]
    [ProducesResponseType<PlanResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PlanResponse>> GetById(int id, CancellationToken ct)
    {
        var plan = await db.Plans.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
        return plan is null ? NotFound() : plan.ToResponse();
    }
}
