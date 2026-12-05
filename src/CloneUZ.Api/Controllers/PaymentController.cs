using System.Security.Claims;
using CloneUZ.Api.Contracts.Payment;
using CloneUZ.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CloneUZ.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class PaymentController(IPaymentService paymentService) : ControllerBase
{
    [HttpPost("process")]
    public async Task<IActionResult> ProcessPayment([FromBody] ProcessPaymentRequest request, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var (response, error, statusCode) = await paymentService.ProcessPaymentAsync(userId, request, ct);
        return response is not null
            ? Ok(response)
            : StatusCode(statusCode, new { status = "Failed", message = error });
    }

    [HttpPost("refund")]
    public async Task<IActionResult> RefundPayment([FromBody] RefundPaymentRequest request, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var (response, error, statusCode) = await paymentService.RefundPaymentAsync(userId, request, ct);
        return response is not null
            ? Ok(response)
            : StatusCode(statusCode, new { status = "Failed", message = error });
    }

    [HttpGet("{transactionId}")]
    public async Task<IActionResult> GetTransactionStatus(string transactionId, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await paymentService.GetTransactionStatusAsync(userId, transactionId, ct);
        return result is not null
            ? Ok(result)
            : NotFound(new { status = "NotFound", message = "Транзакцію не знайдено." });
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyPayments(CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var payments = await paymentService.GetUserPaymentsAsync(userId, ct);
        return Ok(payments);
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}