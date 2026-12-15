using Microsoft.EntityFrameworkCore;
using OnlineMarket.Application.Common.Interfaces;
using OnlineMarket.Application.Common.Models;
using OnlineMarket.Application.DTOs.Reviews;
using OnlineMarket.Domain.Entities;
using OnlineMarket.Domain.Enums;

namespace OnlineMarket.Application.Services;

public class ReviewService : IReviewService
{
    private readonly IApplicationDbContext _db;

    public ReviewService(IApplicationDbContext db) => _db = db;

    public async Task<Result<PagedResult<ReviewDto>>> ListForProductAsync(Guid productId, int page, int pageSize, CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize is < 1 or > 100) pageSize = 20;

        var query = _db.Reviews.Where(r => r.ProductId == productId && !r.IsDeleted);
        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new ReviewDto(
                r.Id, r.ProductId, r.UserId,
                r.User.FirstName + " " + r.User.LastName,
                r.Rating, r.Comment, r.CreatedAt))
            .ToListAsync(ct);

        return Result<PagedResult<ReviewDto>>.Ok(new PagedResult<ReviewDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        });
    }

    public async Task<Result<ProductReviewSummaryDto>> GetSummaryAsync(Guid productId, CancellationToken ct = default)
    {
        var ratings = await _db.Reviews
            .Where(r => r.ProductId == productId && !r.IsDeleted)
            .Select(r => r.Rating)
            .ToListAsync(ct);

        var dist = new Dictionary<int, int> { { 1, 0 }, { 2, 0 }, { 3, 0 }, { 4, 0 }, { 5, 0 } };
        foreach (var r in ratings)
            if (dist.ContainsKey(r)) dist[r]++;

        var avg = ratings.Count == 0 ? 0 : Math.Round(ratings.Average(), 2);
        return Result<ProductReviewSummaryDto>.Ok(new ProductReviewSummaryDto(avg, ratings.Count, dist));
    }

    public async Task<Result<ReviewDto>> GetMineForProductAsync(Guid productId, Guid userId, CancellationToken ct = default)
    {
        var r = await _db.Reviews
            .Include(x => x.User)
            .FirstOrDefaultAsync(x => x.ProductId == productId && x.UserId == userId && !x.IsDeleted, ct);
        if (r is null) return Result<ReviewDto>.NotFound("No review yet");
        return Result<ReviewDto>.Ok(ToDto(r));
    }

    public async Task<Result<ReviewDto>> CreateAsync(Guid productId, Guid userId, CreateReviewDto dto, CancellationToken ct = default)
    {
        if (dto.Rating is < 1 or > 5) return Result<ReviewDto>.Fail("Rating must be between 1 and 5");

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId && !p.IsDeleted, ct);
        if (product is null) return Result<ReviewDto>.NotFound("Product not found");

        var exists = await _db.Reviews.AnyAsync(r => r.ProductId == productId && r.UserId == userId && !r.IsDeleted, ct);
        if (exists) return Result<ReviewDto>.Fail("You already reviewed this product. Use update instead.", 409);

        var hasDelivered = await _db.Orders
            .Where(o => o.UserId == userId && o.Status == OrderStatus.Delivered)
            .AnyAsync(o => o.Items.Any(i => i.ProductId == productId), ct);
        if (!hasDelivered)
            return Result<ReviewDto>.Forbidden("You can only review products from delivered orders");

        var review = new Review
        {
            ProductId = productId,
            UserId = userId,
            Rating = dto.Rating,
            Comment = dto.Comment?.Trim()
        };
        _db.Reviews.Add(review);
        await _db.SaveChangesAsync(ct);

        await RecalculateProductRatingAsync(product, ct);
        await _db.SaveChangesAsync(ct);

        var loaded = await _db.Reviews.Include(r => r.User).FirstAsync(r => r.Id == review.Id, ct);
        return Result<ReviewDto>.Created(ToDto(loaded));
    }

    public async Task<Result<ReviewDto>> UpdateAsync(Guid reviewId, Guid userId, bool isAdmin, UpdateReviewDto dto, CancellationToken ct = default)
    {
        if (dto.Rating is < 1 or > 5) return Result<ReviewDto>.Fail("Rating must be between 1 and 5");

        var review = await _db.Reviews.Include(r => r.User).FirstOrDefaultAsync(r => r.Id == reviewId && !r.IsDeleted, ct);
        if (review is null) return Result<ReviewDto>.NotFound("Review not found");
        if (!isAdmin && review.UserId != userId) return Result<ReviewDto>.Forbidden();

        review.Rating = dto.Rating;
        review.Comment = dto.Comment?.Trim();
        review.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == review.ProductId, ct);
        if (product is not null)
        {
            await RecalculateProductRatingAsync(product, ct);
            await _db.SaveChangesAsync(ct);
        }
        return Result<ReviewDto>.Ok(ToDto(review));
    }

    public async Task<Result> DeleteAsync(Guid reviewId, Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == reviewId && !r.IsDeleted, ct);
        if (review is null) return Result.NotFound("Review not found");
        if (!isAdmin && review.UserId != userId) return Result.Fail("Forbidden", 403);

        review.IsDeleted = true;
        review.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == review.ProductId, ct);
        if (product is not null)
        {
            await RecalculateProductRatingAsync(product, ct);
            await _db.SaveChangesAsync(ct);
        }
        return Result.Ok();
    }

    private async Task RecalculateProductRatingAsync(Product product, CancellationToken ct)
    {
        var stats = await _db.Reviews
            .Where(r => r.ProductId == product.Id && !r.IsDeleted)
            .GroupBy(r => 1)
            .Select(g => new { Count = g.Count(), Avg = g.Average(r => (double)r.Rating) })
            .FirstOrDefaultAsync(ct);

        product.ReviewCount = stats?.Count ?? 0;
        product.Rating = stats is null ? 0 : Math.Round(stats.Avg, 2);
        product.UpdatedAt = DateTime.UtcNow;
    }

    private static ReviewDto ToDto(Review r) =>
        new(r.Id, r.ProductId, r.UserId,
            r.User is null ? string.Empty : (r.User.FirstName + " " + r.User.LastName),
            r.Rating, r.Comment, r.CreatedAt);
}
