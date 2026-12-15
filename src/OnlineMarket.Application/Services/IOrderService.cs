using OnlineMarket.Application.Common.Models;
using OnlineMarket.Application.DTOs.Orders;

namespace OnlineMarket.Application.Services;

public interface IOrderService
{
    Task<Result<OrderDto>> CheckoutAsync(Guid userId, CheckoutDto dto, CancellationToken ct = default);
    Task<Result<PagedResult<OrderDto>>> ListMineAsync(Guid userId, int page, int pageSize, CancellationToken ct = default);
    Task<Result<PagedResult<OrderDto>>> ListAllAsync(int page, int pageSize, CancellationToken ct = default);
    Task<Result<OrderDto>> GetAsync(Guid id, Guid userId, bool isAdmin, CancellationToken ct = default);
    Task<Result<OrderDto>> UpdateStatusAsync(Guid id, UpdateOrderStatusDto dto, CancellationToken ct = default);
    Task<Result> CancelAsync(Guid id, Guid userId, bool isAdmin, CancellationToken ct = default);
}
