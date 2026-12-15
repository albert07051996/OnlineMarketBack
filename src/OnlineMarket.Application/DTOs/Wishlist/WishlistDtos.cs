namespace OnlineMarket.Application.DTOs.Wishlist;

public record WishlistItemDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    string ProductSlug,
    decimal Price,
    decimal? DiscountPrice,
    int Stock,
    double Rating,
    string? PrimaryImageUrl,
    DateTime AddedAt
);
