using Forja.Application.DTOs;
using Forja.Application.Services;
using Forja.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Forja.Api.Controllers;

[ApiController]
[Route("api/payments")]
[Authorize(Roles = "Personal")]
public class PaymentsController : ControllerBase
{
    private readonly PaymentService _paymentService;

    public PaymentsController(PaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PaymentDto>>> List(
        [FromQuery] int? year,
        [FromQuery] int? month,
        [FromQuery] PaymentStatus? status,
        CancellationToken ct)
    {
        var result = await _paymentService.ListAsync(year, month, status, ct);
        return Ok(result);
    }

    [HttpGet("summary")]
    public async Task<ActionResult<PaymentSummaryDto>> Summary(
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken ct)
    {
        var result = await _paymentService.GetSummaryAsync(year, month, ct);
        return Ok(result);
    }

    [HttpPost("generate")]
    public async Task<ActionResult<GeneratePaymentsResponse>> Generate(
        [FromBody] GeneratePaymentsRequest request,
        CancellationToken ct)
    {
        try
        {
            var result = await _paymentService.GenerateMonthlyAsync(request, ct);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id:guid}/mark-paid")]
    public async Task<ActionResult<PaymentDto>> MarkPaid(
        Guid id,
        [FromBody] MarkPaymentPaidRequest request,
        CancellationToken ct)
    {
        var result = await _paymentService.MarkAsPaidAsync(id, request, ct);
        return result is null ? NotFound() : Ok(result);
    }
}
