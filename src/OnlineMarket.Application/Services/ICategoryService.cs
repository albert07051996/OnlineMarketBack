using OnlineMarket.Application.Common.Models;
using OnlineMarket.Application.DTOs.Categories;

namespace OnlineMarket.Application.Services;

public interface ICategoryService
{
    Task<Result<IReadOnlyList<CategoryDto>>> ListAsync(CancellationToken ct = default);
    Task<Result<IReadOnlyList<CategoryTreeDto>>> GetTreeAsync(CancellationToken ct = default);
    Task<Result<CategoryDto>> GetAsync(Guid id, CancellationToken ct = default);
    Task<Result<CategoryDto>> CreateAsync(CreateCategoryDto dto, CancellationToken ct = default);
    Task<Result<CategoryDto>> UpdateAsync(Guid id, UpdateCategoryDto dto, CancellationToken ct = default);
    Task<Result> DeleteAsync(Guid id, CancellationToken ct = default);
}
