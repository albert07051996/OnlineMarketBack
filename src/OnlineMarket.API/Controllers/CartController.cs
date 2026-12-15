using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineMarket.API.Common;
using OnlineMarket.Application.DTOs.Cart;
using OnlineMarket.Application.Services;

namespace OnlineMarket.API.Controllers;

[Authorize]
public class CartController : ApiControllerBase
{
    private readonly ICartService _cart;
    public CartController(ICartService cart) => _cart = cart;

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
        => FromResult(await _cart.GetAsync(CurrentUserId, ct));

    [HttpPost("items")]
    public async Task<IActionResult> Add(AddToCartDto dto, CancellationToken ct)
        => FromResult(await _cart.AddAsync(CurrentUserId, dto, ct));

    [HttpPut("items/{itemId:guid}")]
    public async Task<IActionResult> Update(Guid itemId, UpdateCartItemDto dto, CancellationToken ct)
        => FromResult(await _cart.UpdateAsync(CurrentUserId, itemId, dto, ct));

    [HttpDelete("items/{itemId:guid}")]
    public async Task<IActionResult> Remove(Guid itemId, CancellationToken ct)
        => FromResult(await _cart.RemoveAsync(CurrentUserId, itemId, ct));

    [HttpDelete]
    public async Task<IActionResult> Clear(CancellationToken ct)
        => FromResult(await _cart.ClearAsync(CurrentUserId, ct));
}
