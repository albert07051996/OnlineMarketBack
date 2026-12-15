using Microsoft.EntityFrameworkCore;
using OnlineMarket.Application.Common.Interfaces;
using OnlineMarket.Application.Common.Models;
using OnlineMarket.Application.DTOs.Users;
using OnlineMarket.Domain.Entities;
using OnlineMarket.Domain.Enums;

namespace OnlineMarket.Application.Services;

public class UserService : IUserService
{
    private readonly IApplicationDbContext _db;
    private readonly ICloudinaryService _cloudinary;

    public UserService(IApplicationDbContext db, ICloudinaryService cloudinary)
    {
        _db = db;
        _cloudinary = cloudinary;
    }

    public async Task<Result<UserProfileDto>> GetProfileAsync(Guid userId, CancellationToken ct = default)
    {
        var u = await _db.Users.FindAsync(new object?[] { userId }, ct);
        return u is null ? Result<UserProfileDto>.NotFound("User not found") : Result<UserProfileDto>.Ok(ToDto(u));
    }

    public async Task<Result<UserProfileDto>> UpdateProfileAsync(Guid userId, UpdateProfileDto dto, CancellationToken ct = default)
    {
        var u = await _db.Users.FindAsync(new object?[] { userId }, ct);
        if (u is null) return Result<UserProfileDto>.NotFound("User not found");

        u.FirstName = dto.FirstName.Trim();
        u.LastName = dto.LastName.Trim();
        u.PhoneNumber = dto.PhoneNumber;
        u.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Result<UserProfileDto>.Ok(ToDto(u));
    }

    public async Task<Result<UserProfileDto>> UpdateAvatarAsync(Guid userId, ImageUploadRequest image, CancellationToken ct = default)
    {
        var u = await _db.Users.FindAsync(new object?[] { userId }, ct);
        if (u is null) return Result<UserProfileDto>.NotFound("User not found");

        if (!string.IsNullOrEmpty(u.AvatarPublicId))
            await _cloudinary.DeleteImageAsync(u.AvatarPublicId, ct);

        var upload = await _cloudinary.UploadImageAsync(image, "avatars", ct);
        u.AvatarUrl = upload.Url;
        u.AvatarPublicId = upload.PublicId;
        u.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Result<UserProfileDto>.Ok(ToDto(u));
    }

    public async Task<Result<IReadOnlyList<AddressDto>>> ListAddressesAsync(Guid userId, CancellationToken ct = default)
    {
        var items = await _db.Addresses
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.IsDefault).ThenBy(a => a.CreatedAt)
            .Select(a => new AddressDto(a.Id, a.FullName, a.PhoneNumber, a.Country, a.City, a.District,
                a.Neighborhood, a.Street, a.Building, a.Apartment, a.PostalCode, a.Latitude, a.Longitude, a.IsDefault))
            .ToListAsync(ct);
        return Result<IReadOnlyList<AddressDto>>.Ok(items);
    }

    public async Task<Result<AddressDto>> AddAddressAsync(Guid userId, CreateAddressDto dto, CancellationToken ct = default)
    {
        if (dto.IsDefault)
            foreach (var a in _db.Addresses.Where(a => a.UserId == userId)) a.IsDefault = false;

        var address = new Address
        {
            UserId = userId,
            FullName = dto.FullName, PhoneNumber = dto.PhoneNumber,
            Country = dto.Country, City = dto.City,
            District = dto.District, Neighborhood = dto.Neighborhood, Street = dto.Street,
            Building = dto.Building, Apartment = dto.Apartment,
            PostalCode = dto.PostalCode,
            Latitude = dto.Latitude, Longitude = dto.Longitude,
            IsDefault = dto.IsDefault
        };
        _db.Addresses.Add(address);
        await _db.SaveChangesAsync(ct);

        return Result<AddressDto>.Created(new AddressDto(address.Id, address.FullName, address.PhoneNumber,
            address.Country, address.City, address.District, address.Neighborhood,
            address.Street, address.Building, address.Apartment,
            address.PostalCode, address.Latitude, address.Longitude, address.IsDefault));
    }

    public async Task<Result> DeleteAddressAsync(Guid userId, Guid addressId, CancellationToken ct = default)
    {
        var address = await _db.Addresses.FirstOrDefaultAsync(a => a.Id == addressId && a.UserId == userId, ct);
        if (address is null) return Result.NotFound("Address not found");
        _db.Addresses.Remove(address);
        await _db.SaveChangesAsync(ct);
        return Result.Ok();
    }

    public async Task<Result<PagedResult<AdminUserDto>>> ListUsersAsync(string? search, int page, int pageSize, CancellationToken ct = default)
    {
        var query = _db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(u =>
                u.Email.ToLower().Contains(s) ||
                u.FirstName.ToLower().Contains(s) ||
                u.LastName.ToLower().Contains(s));
        }
        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(u => new AdminUserDto(
                u.Id, u.Email, u.FirstName, u.LastName, u.PhoneNumber,
                u.Role.ToString(), u.EmailConfirmed, u.CreatedAt,
                _db.Orders.Count(o => o.UserId == u.Id)))
            .ToListAsync(ct);
        return Result<PagedResult<AdminUserDto>>.Ok(new PagedResult<AdminUserDto>
        {
            Items = items, Page = page, PageSize = pageSize, TotalCount = totalCount,
        });
    }

    public async Task<Result<AdminUserDto>> UpdateUserRoleAsync(Guid userId, UpdateUserRoleDto dto, CancellationToken ct = default)
    {
        if (!Enum.TryParse<UserRole>(dto.Role, ignoreCase: true, out var role))
            return Result<AdminUserDto>.Fail("Invalid role");

        var u = await _db.Users.FindAsync(new object?[] { userId }, ct);
        if (u is null) return Result<AdminUserDto>.NotFound("User not found");

        u.Role = role;
        u.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        var orderCount = await _db.Orders.CountAsync(o => o.UserId == u.Id, ct);
        return Result<AdminUserDto>.Ok(new AdminUserDto(
            u.Id, u.Email, u.FirstName, u.LastName, u.PhoneNumber,
            u.Role.ToString(), u.EmailConfirmed, u.CreatedAt, orderCount));
    }

    public async Task<Result<DashboardStatsDto>> GetDashboardStatsAsync(CancellationToken ct = default)
    {
        var totalUsers = await _db.Users.CountAsync(ct);
        var totalProducts = await _db.Products.CountAsync(ct);
        var totalCategories = await _db.Categories.CountAsync(ct);
        var totalOrders = await _db.Orders.CountAsync(ct);
        var pendingOrders = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Pending, ct);
        var totalRevenue = await _db.Orders
            .Where(o => o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Refunded)
            .SumAsync(o => (decimal?)o.Total, ct) ?? 0;
        var lowStock = await _db.Products.CountAsync(p => p.IsActive && p.Stock < 5, ct);

        return Result<DashboardStatsDto>.Ok(new DashboardStatsDto(
            totalUsers, totalProducts, totalCategories, totalOrders,
            pendingOrders, totalRevenue, lowStock));
    }

    private static UserProfileDto ToDto(User u) =>
        new(u.Id, u.Email, u.FirstName, u.LastName, u.PhoneNumber, u.AvatarUrl, u.Role.ToString());
}
