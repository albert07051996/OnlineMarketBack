using OnlineMarket.Application.Common.Interfaces;
using OnlineMarket.Application.Common.Models;
using OnlineMarket.Application.DTOs.Products;

namespace OnlineMarket.Application.Services;

public record ProductFilter(
    string? Search,
    Guid? CategoryId,
    decimal? MinPrice,
    decimal? MaxPrice,
    bool? IsFeatured,
    string? SortBy,
    int Page = 1,
    int PageSize = 20
);

public interface IProductService
{
    Task<Result<PagedResult<ProductListItemDto>>> ListAsync(ProductFilter filter, CancellationToken ct = default);
    Task<Result<ProductDetailDto>> GetAsync(Guid id, CancellationToken ct = default);
    Task<Result<ProductDetailDto>> GetBySlugAsync(string slug, CancellationToken ct = default);
    Task<Result<ProductDetailDto>> CreateAsync(Guid sellerId, CreateProductDto dto, CancellationToken ct = default);
    Task<Result<ProductDetailDto>> UpdateAsync(Guid id, Guid sellerId, bool isAdmin, UpdateProductDto dto, CancellationToken ct = default);
    Task<Result> DeleteAsync(Guid id, Guid sellerId, bool isAdmin, CancellationToken ct = default);
    Task<Result<ProductImageDto>> AddImageAsync(Guid productId, Guid sellerId, bool isAdmin, ImageUploadRequest image, bool isPrimary, CancellationToken ct = default);
    Task<Result> RemoveImageAsync(Guid productId, Guid imageId, Guid sellerId, bool isAdmin, CancellationToken ct = default);
}
