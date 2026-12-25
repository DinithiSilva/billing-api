using BillingApi.Contracts;
using BillingApi.Data;
using BillingApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BillingApi.Controllers;

[ApiController]
[Route("subscriptions")]
public class SubscriptionsController(SubscriptionService subscriptions, BillingDbContext db) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<SubscriptionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SubscriptionResponse>> Create(CreateSubscriptionRequest request, CancellationToken ct)
    {
        var subscription = await subscriptions.CreateAsync(request.CustomerId, request.PlanId, request.StartDate, ct);
        return CreatedAtAction(nameof(GetById), new { id = subscription.Id }, subscription.ToResponse());
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<SubscriptionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubscriptionResponse>> GetById(int id, CancellationToken ct)
    {
        var subscription = await db.Subscriptions.AsNoTracking()
            .Include(s => s.Plan)
            .FirstOrDefaultAsync(s => s.Id == id, ct);
        return subscription is null ? NotFound() : subscription.ToResponse();
    }

    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType<SubscriptionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<SubscriptionResponse> Cancel(int id, CancellationToken ct) =>
        (await subscriptions.CancelAsync(id, ct)).ToResponse();

    [HttpPost("{id:int}/change-plan")]
    [ProducesResponseType<SubscriptionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<SubscriptionResponse> ChangePlan(int id, ChangePlanRequest request, CancellationToken ct) =>
        (await subscriptions.ChangePlanAsync(id, request.PlanId, ct)).ToResponse();
}
