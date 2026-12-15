using OnlineMarket.Application.Common.Models;
using OnlineMarket.Application.DTOs.Wishlist;

namespace OnlineMarket.Application.Services;

public interface IWishlistService
{
    Task<Result<IReadOnlyList<WishlistItemDto>>> ListAsync(Guid userId, CancellationToken ct = default);
    Task<Result<IReadOnlyList<Guid>>> ListIdsAsync(Guid userId, CancellationToken ct = default);
    Task<Result<WishlistItemDto>> AddAsync(Guid userId, Guid productId, CancellationToken ct = default);
    Task<Result> RemoveAsync(Guid userId, Guid productId, CancellationToken ct = default);
    Task<Result> ClearAsync(Guid userId, CancellationToken ct = default);
}
