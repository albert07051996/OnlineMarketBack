using OnlineMarket.Application.Common.Models;
using OnlineMarket.Application.DTOs.Reviews;

namespace OnlineMarket.Application.Services;

public interface IReviewService
{
    Task<Result<PagedResult<ReviewDto>>> ListForProductAsync(Guid productId, int page, int pageSize, CancellationToken ct = default);
    Task<Result<ProductReviewSummaryDto>> GetSummaryAsync(Guid productId, CancellationToken ct = default);
    Task<Result<ReviewDto>> GetMineForProductAsync(Guid productId, Guid userId, CancellationToken ct = default);
    Task<Result<ReviewDto>> CreateAsync(Guid productId, Guid userId, CreateReviewDto dto, CancellationToken ct = default);
    Task<Result<ReviewDto>> UpdateAsync(Guid reviewId, Guid userId, bool isAdmin, UpdateReviewDto dto, CancellationToken ct = default);
    Task<Result> DeleteAsync(Guid reviewId, Guid userId, bool isAdmin, CancellationToken ct = default);
}
