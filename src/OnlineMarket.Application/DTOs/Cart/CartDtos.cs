namespace OnlineMarket.Application.DTOs.Cart;

public record CartItemDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    string? ProductImageUrl,
    decimal UnitPrice,
    decimal? DiscountPrice,
    int Quantity,
    int Stock,
    decimal LineTotal
);

public record CartDto(IReadOnlyList<CartItemDto> Items, decimal Subtotal, int ItemCount);

public record AddToCartDto(Guid ProductId, int Quantity);

public record UpdateCartItemDto(int Quantity);
