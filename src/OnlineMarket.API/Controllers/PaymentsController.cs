using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineMarket.API.Common;
using OnlineMarket.Application.DTOs.Payments;
using OnlineMarket.Application.Services;

namespace OnlineMarket.API.Controllers;

public class PaymentsController : ApiControllerBase
{
    private readonly IPaymentService _payments;
    public PaymentsController(IPaymentService payments) => _payments = payments;

    [Authorize]
    [HttpPost("intent/{orderId:guid}")]
    public async Task<IActionResult> CreateIntent(Guid orderId, [FromQuery] string? provider, CancellationToken ct)
        => FromResult(await _payments.CreateIntentAsync(orderId, CurrentUserId, IsAdmin, provider, ct));

    [Authorize]
    [HttpGet("status/{orderId:guid}")]
    public async Task<IActionResult> Status(Guid orderId, CancellationToken ct)
        => FromResult(await _payments.GetStatusAsync(orderId, CurrentUserId, IsAdmin, ct));

    [AllowAnonymous]
    [HttpPost("webhook")]
    public async Task<IActionResult> Webhook(PaymentWebhookDto dto, CancellationToken ct)
        => FromResult(await _payments.HandleWebhookAsync(dto, ct));
}
