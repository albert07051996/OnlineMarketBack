namespace OnlineMarket.Application.DTOs.Analytics;

public record RevenuePointDto(DateOnly Date, decimal Revenue, int OrderCount);

public record OrdersByStatusDto(string Status, int Count);

public record TopProductDto(
    Guid ProductId,
    string ProductName,
    int UnitsSold,
    decimal Revenue
);

public record TopCategoryDto(
    Guid CategoryId,
    string CategoryName,
    int OrderItems,
    decimal Revenue
);

public record RecentOrderDto(
    Guid Id,
    string OrderNumber,
    string Status,
    decimal Total,
    string CustomerName,
    DateTime CreatedAt
);

public record AnalyticsOverviewDto(
    IReadOnlyList<RevenuePointDto> Revenue,
    IReadOnlyList<OrdersByStatusDto> OrdersByStatus,
    IReadOnlyList<TopProductDto> TopProducts,
    IReadOnlyList<TopCategoryDto> TopCategories,
    IReadOnlyList<RecentOrderDto> RecentOrders,
    decimal AverageOrderValue,
    int NewUsersInRange
);
