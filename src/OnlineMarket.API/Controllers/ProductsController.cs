using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineMarket.API.Common;
using OnlineMarket.Application.DTOs.Products;
using OnlineMarket.Application.Services;
using OnlineMarket.Domain.Enums;

namespace OnlineMarket.API.Controllers;

public class ProductsController : ApiControllerBase
{
    private readonly IProductService _products;
    public ProductsController(IProductService products) => _products = products;

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] Guid? categoryId,
        [FromQuery] decimal? minPrice, [FromQuery] decimal? maxPrice, [FromQuery] bool? isFeatured,
        [FromQuery] string? sortBy, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => FromResult(await _products.ListAsync(
            new ProductFilter(search, categoryId, minPrice, maxPrice, isFeatured, sortBy, page, pageSize), ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
        => FromResult(await _products.GetAsync(id, ct));

    [HttpGet("slug/{slug}")]
    public async Task<IActionResult> GetBySlug(string slug, CancellationToken ct)
        => FromResult(await _products.GetBySlugAsync(slug, ct));

    [Authorize(Roles = nameof(UserRole.Seller) + "," + nameof(UserRole.Admin))]
    [HttpPost]
    public async Task<IActionResult> Create(CreateProductDto dto, CancellationToken ct)
        => FromResult(await _products.CreateAsync(CurrentUserId, dto, ct));

    [Authorize(Roles = nameof(UserRole.Seller) + "," + nameof(UserRole.Admin))]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateProductDto dto, CancellationToken ct)
        => FromResult(await _products.UpdateAsync(id, CurrentUserId, IsAdmin, dto, ct));

    [Authorize(Roles = nameof(UserRole.Seller) + "," + nameof(UserRole.Admin))]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        => FromResult(await _products.DeleteAsync(id, CurrentUserId, IsAdmin, ct));

    [Authorize(Roles = nameof(UserRole.Seller) + "," + nameof(UserRole.Admin))]
    [HttpPost("{id:guid}/images")]
    public async Task<IActionResult> AddImage(Guid id, IFormFile file, [FromQuery] bool isPrimary = false, CancellationToken ct = default)
    {
        if (file is null || file.Length == 0) return BadRequest(new { error = "No file uploaded" });
        return FromResult(await _products.AddImageAsync(id, CurrentUserId, IsAdmin, ToImage(file), isPrimary, ct));
    }

    [Authorize(Roles = nameof(UserRole.Seller) + "," + nameof(UserRole.Admin))]
    [HttpDelete("{id:guid}/images/{imageId:guid}")]
    public async Task<IActionResult> RemoveImage(Guid id, Guid imageId, CancellationToken ct)
        => FromResult(await _products.RemoveImageAsync(id, imageId, CurrentUserId, IsAdmin, ct));
}
