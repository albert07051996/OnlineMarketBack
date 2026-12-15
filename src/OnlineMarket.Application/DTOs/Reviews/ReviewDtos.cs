namespace OnlineMarket.Application.DTOs.Reviews;

public record ReviewDto(
    Guid Id,
    Guid ProductId,
    Guid UserId,
    string UserName,
    int Rating,
    string? Comment,
    DateTime CreatedAt
);

public record CreateReviewDto(int Rating, string? Comment);

public record UpdateReviewDto(int Rating, string? Comment);

public record ProductReviewSummaryDto(
    double AverageRating,
    int ReviewCount,
    IReadOnlyDictionary<int, int> Distribution
);
