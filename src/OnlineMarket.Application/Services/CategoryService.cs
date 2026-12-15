using Microsoft.EntityFrameworkCore;
using OnlineMarket.Application.Common.Interfaces;
using OnlineMarket.Application.Common.Models;
using OnlineMarket.Application.DTOs.Categories;
using OnlineMarket.Domain.Entities;

namespace OnlineMarket.Application.Services;

public class CategoryService : ICategoryService
{
    private readonly IApplicationDbContext _db;

    public CategoryService(IApplicationDbContext db) => _db = db;

    public async Task<Result<IReadOnlyList<CategoryDto>>> ListAsync(CancellationToken ct = default)
    {
        var list = await _db.Categories
            .Where(c => !c.IsDeleted)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Slug, c.Description, c.ImageUrl, c.ParentId,
                c.Products.Count(p => p.IsActive && !p.IsDeleted)))
            .ToListAsync(ct);
        return Result<IReadOnlyList<CategoryDto>>.Ok(list);
    }

    public async Task<Result<IReadOnlyList<CategoryTreeDto>>> GetTreeAsync(CancellationToken ct = default)
    {
        var all = await _db.Categories.Where(c => !c.IsDeleted).ToListAsync(ct);
        IReadOnlyList<CategoryTreeDto> Build(Guid? parent) => all
            .Where(c => c.ParentId == parent)
            .Select(c => new CategoryTreeDto(c.Id, c.Name, c.Slug, c.ImageUrl, Build(c.Id)))
            .ToList();
        return Result<IReadOnlyList<CategoryTreeDto>>.Ok(Build(null));
    }

    public async Task<Result<CategoryDto>> GetAsync(Guid id, CancellationToken ct = default)
    {
        var c = await _db.Categories.FindAsync(new object?[] { id }, ct);
        if (c is null || c.IsDeleted) return Result<CategoryDto>.NotFound("Category not found");
        var count = await _db.Products.CountAsync(p => p.CategoryId == id && p.IsActive && !p.IsDeleted, ct);
        return Result<CategoryDto>.Ok(new CategoryDto(c.Id, c.Name, c.Slug, c.Description, c.ImageUrl, c.ParentId, count));
    }

    public async Task<Result<CategoryDto>> CreateAsync(CreateCategoryDto dto, CancellationToken ct = default)
    {
        var category = new Category
        {
            Name = dto.Name.Trim(),
            Slug = Slugify(dto.Name) + "-" + Guid.NewGuid().ToString("N")[..6],
            Description = dto.Description,
            ParentId = dto.ParentId
        };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync(ct);
        return Result<CategoryDto>.Created(new CategoryDto(category.Id, category.Name, category.Slug, category.Description, category.ImageUrl, category.ParentId, 0));
    }

    public async Task<Result<CategoryDto>> UpdateAsync(Guid id, UpdateCategoryDto dto, CancellationToken ct = default)
    {
        var category = await _db.Categories.FindAsync(new object?[] { id }, ct);
        if (category is null || category.IsDeleted) return Result<CategoryDto>.NotFound("Category not found");

        category.Name = dto.Name.Trim();
        category.Description = dto.Description;
        category.ParentId = dto.ParentId;
        category.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        var count = await _db.Products.CountAsync(p => p.CategoryId == id && p.IsActive && !p.IsDeleted, ct);
        return Result<CategoryDto>.Ok(new CategoryDto(category.Id, category.Name, category.Slug, category.Description, category.ImageUrl, category.ParentId, count));
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var category = await _db.Categories.FindAsync(new object?[] { id }, ct);
        if (category is null || category.IsDeleted) return Result.NotFound("Category not found");
        category.IsDeleted = true;
        category.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Result.Ok();
    }

    private static string Slugify(string s)
    {
        var chars = s.ToLowerInvariant().Where(c => char.IsLetterOrDigit(c) || c == ' ' || c == '-').ToArray();
        return new string(chars).Trim().Replace(' ', '-');
    }
}
