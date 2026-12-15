using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineMarket.API.Common;
using OnlineMarket.Application.DTOs.Orders;
using OnlineMarket.Application.Services;
using OnlineMarket.Domain.Enums;

namespace OnlineMarket.API.Controllers;

[Authorize]
public class OrdersController : ApiControllerBase
{
    private readonly IOrderService _orders;
    public OrdersController(IOrderService orders) => _orders = orders;

    [HttpPost("checkout")]
    public async Task<IActionResult> Checkout(CheckoutDto dto, CancellationToken ct)
        => FromResult(await _orders.CheckoutAsync(CurrentUserId, dto, ct));

    [HttpGet("mine")]
    public async Task<IActionResult> Mine([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => FromResult(await _orders.ListMineAsync(CurrentUserId, page, pageSize, ct));

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpGet]
    public async Task<IActionResult> All([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => FromResult(await _orders.ListAllAsync(page, pageSize, ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
        => FromResult(await _orders.GetAsync(id, CurrentUserId, IsAdmin, ct));

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPut("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, UpdateOrderStatusDto dto, CancellationToken ct)
        => FromResult(await _orders.UpdateStatusAsync(id, dto, ct));

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
        => FromResult(await _orders.CancelAsync(id, CurrentUserId, IsAdmin, ct));
}
