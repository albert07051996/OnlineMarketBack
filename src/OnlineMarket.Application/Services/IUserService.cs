using OnlineMarket.Application.Common.Interfaces;
using OnlineMarket.Application.Common.Models;
using OnlineMarket.Application.DTOs.Users;

namespace OnlineMarket.Application.Services;

public interface IUserService
{
    Task<Result<UserProfileDto>> GetProfileAsync(Guid userId, CancellationToken ct = default);
    Task<Result<UserProfileDto>> UpdateProfileAsync(Guid userId, UpdateProfileDto dto, CancellationToken ct = default);
    Task<Result<UserProfileDto>> UpdateAvatarAsync(Guid userId, ImageUploadRequest image, CancellationToken ct = default);
    Task<Result<IReadOnlyList<AddressDto>>> ListAddressesAsync(Guid userId, CancellationToken ct = default);
    Task<Result<AddressDto>> AddAddressAsync(Guid userId, CreateAddressDto dto, CancellationToken ct = default);
    Task<Result> DeleteAddressAsync(Guid userId, Guid addressId, CancellationToken ct = default);
    Task<Result<PagedResult<AdminUserDto>>> ListUsersAsync(string? search, int page, int pageSize, CancellationToken ct = default);
    Task<Result<AdminUserDto>> UpdateUserRoleAsync(Guid userId, UpdateUserRoleDto dto, CancellationToken ct = default);
    Task<Result<DashboardStatsDto>> GetDashboardStatsAsync(CancellationToken ct = default);
}

public record DashboardStatsDto(
    int TotalUsers,
    int TotalProducts,
    int TotalCategories,
    int TotalOrders,
    int PendingOrders,
    decimal TotalRevenue,
    int LowStockProducts
);
