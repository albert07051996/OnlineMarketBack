using Microsoft.EntityFrameworkCore;
using OnlineMarket.Application.Common.Interfaces;
using OnlineMarket.Application.Common.Models;
using OnlineMarket.Application.DTOs.Cart;
using OnlineMarket.Domain.Entities;

namespace OnlineMarket.Application.Services;

public class CartService : ICartService
{
    private readonly IApplicationDbContext _db;

    public CartService(IApplicationDbContext db) => _db = db;

    public async Task<Result<CartDto>> GetAsync(Guid userId, CancellationToken ct = default)
        => Result<CartDto>.Ok(await BuildCartAsync(userId, ct));

    public async Task<Result<CartDto>> AddAsync(Guid userId, AddToCartDto dto, CancellationToken ct = default)
    {
        if (dto.Quantity <= 0) return Result<CartDto>.Fail("Quantity must be positive");

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == dto.ProductId && p.IsActive && !p.IsDeleted, ct);
        if (product is null) return Result<CartDto>.NotFound("Product not found");

        var existing = await _db.CartItems.FirstOrDefaultAsync(i => i.UserId == userId && i.ProductId == dto.ProductId, ct);
        if (existing is null)
        {
            if (dto.Quantity > product.Stock) return Result<CartDto>.Fail("Not enough stock");
            _db.CartItems.Add(new CartItem { UserId = userId, ProductId = dto.ProductId, Quantity = dto.Quantity });
        }
        else
        {
            var target = existing.Quantity + dto.Quantity;
            if (target > product.Stock) return Result<CartDto>.Fail("Not enough stock");
            existing.Quantity = target;
            existing.UpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync(ct);
        return Result<CartDto>.Ok(await BuildCartAsync(userId, ct));
    }

    public async Task<Result<CartDto>> UpdateAsync(Guid userId, Guid itemId, UpdateCartItemDto dto, CancellationToken ct = default)
    {
        var item = await _db.CartItems.Include(i => i.Product).FirstOrDefaultAsync(i => i.Id == itemId && i.UserId == userId, ct);
        if (item is null) return Result<CartDto>.NotFound("Cart item not found");
        if (dto.Quantity <= 0) return Result<CartDto>.Fail("Quantity must be positive");
        if (dto.Quantity > item.Product.Stock) return Result<CartDto>.Fail("Not enough stock");

        item.Quantity = dto.Quantity;
        item.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Result<CartDto>.Ok(await BuildCartAsync(userId, ct));
    }

    public async Task<Result<CartDto>> RemoveAsync(Guid userId, Guid itemId, CancellationToken ct = default)
    {
        var item = await _db.CartItems.FirstOrDefaultAsync(i => i.Id == itemId && i.UserId == userId, ct);
        if (item is null) return Result<CartDto>.NotFound("Cart item not found");
        _db.CartItems.Remove(item);
        await _db.SaveChangesAsync(ct);
        return Result<CartDto>.Ok(await BuildCartAsync(userId, ct));
    }

    public async Task<Result> ClearAsync(Guid userId, CancellationToken ct = default)
    {
        var items = await _db.CartItems.Where(i => i.UserId == userId).ToListAsync(ct);
        foreach (var i in items) _db.CartItems.Remove(i);
        await _db.SaveChangesAsync(ct);
        return Result.Ok();
    }

    private async Task<CartDto> BuildCartAsync(Guid userId, CancellationToken ct)
    {
        var items = await _db.CartItems
            .Where(i => i.UserId == userId)
            .Include(i => i.Product).ThenInclude(p => p.Images)
            .ToListAsync(ct);

        var dtos = items.Select(i =>
        {
            var unit = i.Product.DiscountPrice ?? i.Product.Price;
            return new CartItemDto(
                i.Id, i.ProductId, i.Product.Name,
                i.Product.Images.OrderByDescending(x => x.IsPrimary).Select(x => x.Url).FirstOrDefault(),
                i.Product.Price, i.Product.DiscountPrice,
                i.Quantity, i.Product.Stock, unit * i.Quantity);
        }).ToList();

        return new CartDto(dtos, dtos.Sum(x => x.LineTotal), dtos.Sum(x => x.Quantity));
    }
}
