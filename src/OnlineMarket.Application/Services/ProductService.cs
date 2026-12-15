using Microsoft.EntityFrameworkCore;
using OnlineMarket.Application.Common.Interfaces;
using OnlineMarket.Application.Common.Models;
using OnlineMarket.Application.DTOs.Products;
using OnlineMarket.Domain.Entities;

namespace OnlineMarket.Application.Services;

public class ProductService : IProductService
{
    private readonly IApplicationDbContext _db;
    private readonly ICloudinaryService _cloudinary;

    public ProductService(IApplicationDbContext db, ICloudinaryService cloudinary)
    {
        _db = db;
        _cloudinary = cloudinary;
    }

    public async Task<Result<PagedResult<ProductListItemDto>>> ListAsync(ProductFilter filter, CancellationToken ct = default)
    {
        var query = _db.Products
            .Include(p => p.Category)
            .Include(p => p.Images)
            .Where(p => p.IsActive && !p.IsDeleted);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(term) || p.Description.ToLower().Contains(term));
        }

        if (filter.CategoryId.HasValue)
            query = query.Where(p => p.CategoryId == filter.CategoryId);

        if (filter.MinPrice.HasValue)
            query = query.Where(p => (p.DiscountPrice ?? p.Price) >= filter.MinPrice);

        if (filter.MaxPrice.HasValue)
            query = query.Where(p => (p.DiscountPrice ?? p.Price) <= filter.MaxPrice);

        if (filter.IsFeatured.HasValue)
            query = query.Where(p => p.IsFeatured == filter.IsFeatured);

        query = filter.SortBy switch
        {
            "price_asc" => query.OrderBy(p => p.DiscountPrice ?? p.Price),
            "price_desc" => query.OrderByDescending(p => p.DiscountPrice ?? p.Price),
            "rating" => query.OrderByDescending(p => p.Rating),
            "oldest" => query.OrderBy(p => p.CreatedAt),
            _ => query.OrderByDescending(p => p.CreatedAt)
        };

        var total = await query.CountAsync(ct);
        var page = Math.Max(1, filter.Page);
        var size = Math.Clamp(filter.PageSize, 1, 100);

        var items = await query
            .Skip((page - 1) * size)
            .Take(size)
            .Select(p => new ProductListItemDto(
                p.Id, p.Name, p.Slug, p.Price, p.DiscountPrice, p.Stock,
                p.Rating, p.ReviewCount,
                p.Images.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.SortOrder).Select(i => i.Url).FirstOrDefault(),
                p.CategoryId, p.Category.Name))
            .ToListAsync(ct);

        return Result<PagedResult<ProductListItemDto>>.Ok(new PagedResult<ProductListItemDto>
        {
            Items = items,
            Page = page,
            PageSize = size,
            TotalCount = total
        });
    }

    public async Task<Result<ProductDetailDto>> GetAsync(Guid id, CancellationToken ct = default)
    {
        var product = await LoadWithDetailsAsync().FirstOrDefaultAsync(p => p.Id == id, ct);
        return product is null ? Result<ProductDetailDto>.NotFound("Product not found") : Result<ProductDetailDto>.Ok(ToDetailDto(product));
    }

    public async Task<Result<ProductDetailDto>> GetBySlugAsync(string slug, CancellationToken ct = default)
    {
        var product = await LoadWithDetailsAsync().FirstOrDefaultAsync(p => p.Slug == slug, ct);
        return product is null ? Result<ProductDetailDto>.NotFound("Product not found") : Result<ProductDetailDto>.Ok(ToDetailDto(product));
    }

    public async Task<Result<ProductDetailDto>> CreateAsync(Guid sellerId, CreateProductDto dto, CancellationToken ct = default)
    {
        var categoryExists = await _db.Categories.AnyAsync(c => c.Id == dto.CategoryId, ct);
        if (!categoryExists) return Result<ProductDetailDto>.Fail("Category not found", 404);

        var product = new Product
        {
            Name = dto.Name.Trim(),
            Slug = Slugify(dto.Name) + "-" + Guid.NewGuid().ToString("N")[..6],
            Description = dto.Description,
            Price = dto.Price,
            DiscountPrice = dto.DiscountPrice,
            Stock = dto.Stock,
            Sku = dto.Sku,
            CategoryId = dto.CategoryId,
            SellerId = sellerId,
            IsFeatured = dto.IsFeatured
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync(ct);

        var created = await LoadWithDetailsAsync().FirstAsync(p => p.Id == product.Id, ct);
        return Result<ProductDetailDto>.Created(ToDetailDto(created));
    }

    public async Task<Result<ProductDetailDto>> UpdateAsync(Guid id, Guid sellerId, bool isAdmin, UpdateProductDto dto, CancellationToken ct = default)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (product is null) return Result<ProductDetailDto>.NotFound("Product not found");
        if (!isAdmin && product.SellerId != sellerId) return Result<ProductDetailDto>.Forbidden();

        product.Name = dto.Name.Trim();
        product.Description = dto.Description;
        product.Price = dto.Price;
        product.DiscountPrice = dto.DiscountPrice;
        product.Stock = dto.Stock;
        product.Sku = dto.Sku;
        product.CategoryId = dto.CategoryId;
        product.IsFeatured = dto.IsFeatured;
        product.IsActive = dto.IsActive;
        product.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        var updated = await LoadWithDetailsAsync().FirstAsync(p => p.Id == id, ct);
        return Result<ProductDetailDto>.Ok(ToDetailDto(updated));
    }

    public async Task<Result> DeleteAsync(Guid id, Guid sellerId, bool isAdmin, CancellationToken ct = default)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (product is null) return Result.NotFound("Product not found");
        if (!isAdmin && product.SellerId != sellerId) return Result.Fail("Forbidden", 403);

        product.IsDeleted = true;
        product.IsActive = false;
        product.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Result.Ok();
    }

    public async Task<Result<ProductImageDto>> AddImageAsync(Guid productId, Guid sellerId, bool isAdmin, ImageUploadRequest image, bool isPrimary, CancellationToken ct = default)
    {
        var product = await _db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == productId, ct);
        if (product is null) return Result<ProductImageDto>.NotFound("Product not found");
        if (!isAdmin && product.SellerId != sellerId) return Result<ProductImageDto>.Forbidden();

        var upload = await _cloudinary.UploadImageAsync(image, "products", ct);

        if (isPrimary)
            foreach (var existing in product.Images) existing.IsPrimary = false;

        var pimage = new ProductImage
        {
            ProductId = product.Id,
            Url = upload.Url,
            PublicId = upload.PublicId,
            IsPrimary = isPrimary || product.Images.Count == 0,
            SortOrder = product.Images.Count
        };

        _db.ProductImages.Add(pimage);
        await _db.SaveChangesAsync(ct);

        return Result<ProductImageDto>.Created(new ProductImageDto(pimage.Id, pimage.Url, pimage.IsPrimary, pimage.SortOrder));
    }

    public async Task<Result> RemoveImageAsync(Guid productId, Guid imageId, Guid sellerId, bool isAdmin, CancellationToken ct = default)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId, ct);
        if (product is null) return Result.NotFound("Product not found");
        if (!isAdmin && product.SellerId != sellerId) return Result.Fail("Forbidden", 403);

        var image = await _db.ProductImages.FirstOrDefaultAsync(i => i.Id == imageId && i.ProductId == productId, ct);
        if (image is null) return Result.NotFound("Image not found");

        await _cloudinary.DeleteImageAsync(image.PublicId, ct);
        _db.ProductImages.Remove(image);
        await _db.SaveChangesAsync(ct);
        return Result.Ok();
    }

    private IQueryable<Product> LoadWithDetailsAsync() =>
        _db.Products
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .Include(p => p.Images)
            .Where(p => !p.IsDeleted);

    private static ProductDetailDto ToDetailDto(Product p) => new(
        p.Id, p.Name, p.Slug, p.Description, p.Price, p.DiscountPrice, p.Stock, p.Sku,
        p.Rating, p.ReviewCount, p.IsFeatured, p.IsActive,
        p.CategoryId, p.Category.Name,
        p.SellerId, $"{p.Seller.FirstName} {p.Seller.LastName}",
        p.Images.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.SortOrder)
            .Select(i => new ProductImageDto(i.Id, i.Url, i.IsPrimary, i.SortOrder)).ToList()
    );

    private static string Slugify(string s)
    {
        var chars = s.ToLowerInvariant().Where(c => char.IsLetterOrDigit(c) || c == ' ' || c == '-').ToArray();
        return new string(chars).Trim().Replace(' ', '-');
    }
}
