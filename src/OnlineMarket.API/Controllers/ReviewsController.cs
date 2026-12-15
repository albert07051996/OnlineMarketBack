using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineMarket.API.Common;
using OnlineMarket.Application.DTOs.Reviews;
using OnlineMarket.Application.Services;

namespace OnlineMarket.API.Controllers;

[Route("api/products/{productId:guid}/reviews")]
public class ReviewsController : ApiControllerBase
{
    private readonly IReviewService _reviews;
    public ReviewsController(IReviewService reviews) => _reviews = reviews;

    [HttpGet]
    public async Task<IActionResult> List(Guid productId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => FromResult(await _reviews.ListForProductAsync(productId, page, pageSize, ct));

    [HttpGet("summary")]
    public async Task<IActionResult> Summary(Guid productId, CancellationToken ct)
        => FromResult(await _reviews.GetSummaryAsync(productId, ct));

    [Authorize]
    [HttpGet("mine")]
    public async Task<IActionResult> Mine(Guid productId, CancellationToken ct)
        => FromResult(await _reviews.GetMineForProductAsync(productId, CurrentUserId, ct));

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create(Guid productId, CreateReviewDto dto, CancellationToken ct)
        => FromResult(await _reviews.CreateAsync(productId, CurrentUserId, dto, ct));
}

[Route("api/reviews")]
public class ReviewManagementController : ApiControllerBase
{
    private readonly IReviewService _reviews;
    public ReviewManagementController(IReviewService reviews) => _reviews = reviews;

    [Authorize]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateReviewDto dto, CancellationToken ct)
        => FromResult(await _reviews.UpdateAsync(id, CurrentUserId, IsAdmin, dto, ct));

    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        => FromResult(await _reviews.DeleteAsync(id, CurrentUserId, IsAdmin, ct));
}
