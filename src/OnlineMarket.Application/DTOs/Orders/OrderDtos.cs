namespace OnlineMarket.Application.DTOs.Orders;

public record OrderItemDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    string? ProductImageUrl,
    int Quantity,
    decimal UnitPrice,
    decimal TotalPrice
);

public record OrderDto(
    Guid Id,
    string OrderNumber,
    string Status,
    decimal Subtotal,
    decimal ShippingFee,
    decimal Tax,
    decimal Total,
    string? TrackingNumber,
    DateTime CreatedAt,
    DateTime? ShippedAt,
    DateTime? DeliveredAt,
    AddressSummaryDto ShippingAddress,
    IReadOnlyList<OrderItemDto> Items
);

public record AddressSummaryDto(
    string FullName,
    string PhoneNumber,
    string Country,
    string City,
    string? District,
    string? Neighborhood,
    string Street,
    string? Building,
    string? Apartment,
    string? PostalCode,
    double? Latitude,
    double? Longitude
);

public record CheckoutDto(Guid AddressId, string? Notes);

public record UpdateOrderStatusDto(string Status, string? TrackingNumber);
