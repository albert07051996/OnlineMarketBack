using OnlineMarket.Application.Common.Models;
using OnlineMarket.Application.DTOs.Cart;

namespace OnlineMarket.Application.Services;

public interface ICartService
{
    Task<Result<CartDto>> GetAsync(Guid userId, CancellationToken ct = default);
    Task<Result<CartDto>> AddAsync(Guid userId, AddToCartDto dto, CancellationToken ct = default);
    Task<Result<CartDto>> UpdateAsync(Guid userId, Guid itemId, UpdateCartItemDto dto, CancellationToken ct = default);
    Task<Result<CartDto>> RemoveAsync(Guid userId, Guid itemId, CancellationToken ct = default);
    Task<Result> ClearAsync(Guid userId, CancellationToken ct = default);
}
