using Microsoft.EntityFrameworkCore;
using OnlineMarket.Application.Common.Interfaces;
using OnlineMarket.Application.Common.Models;
using OnlineMarket.Application.DTOs.Wishlist;
using OnlineMarket.Domain.Entities;

namespace OnlineMarket.Application.Services;

public class WishlistService : IWishlistService
{
    private readonly IApplicationDbContext _db;
    public WishlistService(IApplicationDbContext db) => _db = db;

    public async Task<Result<IReadOnlyList<WishlistItemDto>>> ListAsync(Guid userId, CancellationToken ct = default)
    {
        var items = await _db.WishlistItems
            .Where(w => w.UserId == userId && !w.IsDeleted && !w.Product.IsDeleted)
            .OrderByDescending(w => w.CreatedAt)
            .Select(w => new WishlistItemDto(
                w.Id,
                w.ProductId,
                w.Product.Name,
                w.Product.Slug,
                w.Product.Price,
                w.Product.DiscountPrice,
                w.Product.Stock,
                w.Product.Rating,
                w.Product.Images
                    .OrderByDescending(i => i.IsPrimary).ThenBy(i => i.SortOrder)
                    .Select(i => i.Url)
                    .FirstOrDefault(),
                w.CreatedAt))
            .ToListAsync(ct);
        return Result<IReadOnlyList<WishlistItemDto>>.Ok(items);
    }

    public async Task<Result<IReadOnlyList<Guid>>> ListIdsAsync(Guid userId, CancellationToken ct = default)
    {
        var ids = await _db.WishlistItems
            .Where(w => w.UserId == userId && !w.IsDeleted)
            .Select(w => w.ProductId)
            .ToListAsync(ct);
        return Result<IReadOnlyList<Guid>>.Ok(ids);
    }

    public async Task<Result<WishlistItemDto>> AddAsync(Guid userId, Guid productId, CancellationToken ct = default)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId && !p.IsDeleted, ct);
        if (product is null) return Result<WishlistItemDto>.NotFound("Product not found");

        var existing = await _db.WishlistItems
            .FirstOrDefaultAsync(w => w.UserId == userId && w.ProductId == productId, ct);
        if (existing is not null)
        {
            if (existing.IsDeleted) { existing.IsDeleted = false; existing.UpdatedAt = DateTime.UtcNow; }
        }
        else
        {
            existing = new WishlistItem { UserId = userId, ProductId = productId };
            _db.WishlistItems.Add(existing);
        }
        await _db.SaveChangesAsync(ct);

        var primary = await _db.ProductImages
            .Where(i => i.ProductId == productId)
            .OrderByDescending(i => i.IsPrimary).ThenBy(i => i.SortOrder)
            .Select(i => i.Url)
            .FirstOrDefaultAsync(ct);

        return Result<WishlistItemDto>.Created(new WishlistItemDto(
            existing.Id, product.Id, product.Name, product.Slug,
            product.Price, product.DiscountPrice, product.Stock, product.Rating,
            primary, existing.CreatedAt));
    }

    public async Task<Result> RemoveAsync(Guid userId, Guid productId, CancellationToken ct = default)
    {
        var item = await _db.WishlistItems
            .FirstOrDefaultAsync(w => w.UserId == userId && w.ProductId == productId && !w.IsDeleted, ct);
        if (item is null) return Result.NotFound("Not in wishlist");
        item.IsDeleted = true;
        item.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Result.Ok();
    }

    public async Task<Result> ClearAsync(Guid userId, CancellationToken ct = default)
    {
        var items = await _db.WishlistItems.Where(w => w.UserId == userId && !w.IsDeleted).ToListAsync(ct);
        foreach (var i in items) { i.IsDeleted = true; i.UpdatedAt = DateTime.UtcNow; }
        await _db.SaveChangesAsync(ct);
        return Result.Ok();
    }
}
