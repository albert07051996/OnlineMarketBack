using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineMarket.API.Common;
using OnlineMarket.Application.Services;

namespace OnlineMarket.API.Controllers;

[Authorize]
public class WishlistController : ApiControllerBase
{
    private readonly IWishlistService _wishlist;
    public WishlistController(IWishlistService wishlist) => _wishlist = wishlist;

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) => FromResult(await _wishlist.ListAsync(CurrentUserId, ct));

    [HttpGet("ids")]
    public async Task<IActionResult> Ids(CancellationToken ct) => FromResult(await _wishlist.ListIdsAsync(CurrentUserId, ct));

    [HttpPost("{productId:guid}")]
    public async Task<IActionResult> Add(Guid productId, CancellationToken ct) => FromResult(await _wishlist.AddAsync(CurrentUserId, productId, ct));

    [HttpDelete("{productId:guid}")]
    public async Task<IActionResult> Remove(Guid productId, CancellationToken ct) => FromResult(await _wishlist.RemoveAsync(CurrentUserId, productId, ct));

    [HttpDelete]
    public async Task<IActionResult> Clear(CancellationToken ct) => FromResult(await _wishlist.ClearAsync(CurrentUserId, ct));
}
