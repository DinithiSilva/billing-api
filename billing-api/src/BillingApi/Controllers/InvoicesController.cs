using BillingApi.Contracts;
using BillingApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace BillingApi.Controllers;

[ApiController]
[Route("invoices")]
public class InvoicesController(InvoiceService invoices) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<InvoiceResponse>> List([FromQuery] int customerId, CancellationToken ct) =>
        (await invoices.ListForCustomerAsync(customerId, ct)).Select(i => i.ToResponse());

    [HttpPost("{id:int}/pay")]
    [ProducesResponseType<InvoiceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<InvoiceResponse> Pay(int id, CancellationToken ct) =>
        (await invoices.PayAsync(id, ct)).ToResponse();
}
