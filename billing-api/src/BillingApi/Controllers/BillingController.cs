using BillingApi.Contracts;
using BillingApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace BillingApi.Controllers;

[ApiController]
[Route("billing")]
public class BillingController(BillingService billing) : ControllerBase
{
    [HttpPost("run")]
    [ProducesResponseType<BillingRunResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<BillingRunResponse> Run(RunBillingRequest request, CancellationToken ct)
    {
        var (start, end, created, skipped) = await billing.RunAsync(request.Year, request.Month, ct);
        return new BillingRunResponse(start, end, created, skipped);
    }
}
