namespace OnlineMarket.Application.DTOs.Categories;

public record CategoryDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    string? ImageUrl,
    Guid? ParentId,
    int ProductCount
);

public record CategoryTreeDto(
    Guid Id,
    string Name,
    string Slug,
    string? ImageUrl,
    IReadOnlyList<CategoryTreeDto> Children
);

public record CreateCategoryDto(string Name, string? Description, Guid? ParentId);
public record UpdateCategoryDto(string Name, string? Description, Guid? ParentId);
