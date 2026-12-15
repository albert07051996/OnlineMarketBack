namespace OnlineMarket.Application.DTOs.Products;

public record ProductImageDto(Guid Id, string Url, bool IsPrimary, int SortOrder);

public record ProductListItemDto(
    Guid Id,
    string Name,
    string Slug,
    decimal Price,
    decimal? DiscountPrice,
    int Stock,
    double Rating,
    int ReviewCount,
    string? PrimaryImageUrl,
    Guid CategoryId,
    string CategoryName
);

public record ProductDetailDto(
    Guid Id,
    string Name,
    string Slug,
    string Description,
    decimal Price,
    decimal? DiscountPrice,
    int Stock,
    string? Sku,
    double Rating,
    int ReviewCount,
    bool IsFeatured,
    bool IsActive,
    Guid CategoryId,
    string CategoryName,
    Guid SellerId,
    string SellerName,
    IReadOnlyList<ProductImageDto> Images
);

public record CreateProductDto(
    string Name,
    string Description,
    decimal Price,
    decimal? DiscountPrice,
    int Stock,
    string? Sku,
    Guid CategoryId,
    bool IsFeatured
);

public record UpdateProductDto(
    string Name,
    string Description,
    decimal Price,
    decimal? DiscountPrice,
    int Stock,
    string? Sku,
    Guid CategoryId,
    bool IsFeatured,
    bool IsActive
);
