using Microsoft.EntityFrameworkCore;
using OnlineMarket.Application.Common.Interfaces;
using OnlineMarket.Application.Common.Models;
using OnlineMarket.Application.DTOs.Orders;
using OnlineMarket.Domain.Entities;
using OnlineMarket.Domain.Enums;

namespace OnlineMarket.Application.Services;

public class OrderService : IOrderService
{
    private const decimal ShippingFee = 5m;
    private const decimal TaxRate = 0.0m;

    private readonly IApplicationDbContext _db;
    private readonly INotificationService _notifications;

    public OrderService(IApplicationDbContext db, INotificationService notifications)
    {
        _db = db;
        _notifications = notifications;
    }

    public async Task<Result<OrderDto>> CheckoutAsync(Guid userId, CheckoutDto dto, CancellationToken ct = default)
    {
        var address = await _db.Addresses.FirstOrDefaultAsync(a => a.Id == dto.AddressId && a.UserId == userId, ct);
        if (address is null) return Result<OrderDto>.NotFound("Address not found");

        var cartItems = await _db.CartItems
            .Where(i => i.UserId == userId)
            .Include(i => i.Product).ThenInclude(p => p.Images)
            .ToListAsync(ct);

        if (cartItems.Count == 0) return Result<OrderDto>.Fail("Cart is empty");

        foreach (var item in cartItems)
            if (item.Quantity > item.Product.Stock)
                return Result<OrderDto>.Fail($"'{item.Product.Name}' has insufficient stock");

        var subtotal = cartItems.Sum(i => (i.Product.DiscountPrice ?? i.Product.Price) * i.Quantity);
        var tax = Math.Round(subtotal * TaxRate, 2);
        var total = subtotal + ShippingFee + tax;

        var order = new Order
        {
            UserId = userId,
            OrderNumber = GenerateOrderNumber(),
            Status = OrderStatus.Pending,
            Subtotal = subtotal,
            ShippingFee = ShippingFee,
            Tax = tax,
            Total = total,
            Notes = dto.Notes,
            ShippingAddressId = address.Id,
            Items = cartItems.Select(i =>
            {
                var unit = i.Product.DiscountPrice ?? i.Product.Price;
                return new OrderItem
                {
                    ProductId = i.ProductId,
                    ProductName = i.Product.Name,
                    ProductImageUrl = i.Product.Images.OrderByDescending(x => x.IsPrimary).Select(x => x.Url).FirstOrDefault(),
                    Quantity = i.Quantity,
                    UnitPrice = unit,
                    TotalPrice = unit * i.Quantity
                };
            }).ToList()
        };

        foreach (var item in cartItems)
        {
            item.Product.Stock -= item.Quantity;
            _db.CartItems.Remove(item);
        }

        _db.Orders.Add(order);
        await _db.SaveChangesAsync(ct);

        var created = await LoadOrderAsync().FirstAsync(o => o.Id == order.Id, ct);

        await _notifications.SendToUserAsync(
            userId,
            "Order placed",
            $"Your order #{created.OrderNumber} has been placed.",
            new Dictionary<string, string> { ["orderId"] = created.Id.ToString(), ["type"] = "order.placed" },
            ct);

        return Result<OrderDto>.Created(ToDto(created));
    }

    public async Task<Result<PagedResult<OrderDto>>> ListMineAsync(Guid userId, int page, int pageSize, CancellationToken ct = default)
        => await PageAsync(q => q.Where(o => o.UserId == userId), page, pageSize, ct);

    public async Task<Result<PagedResult<OrderDto>>> ListAllAsync(int page, int pageSize, CancellationToken ct = default)
        => await PageAsync(q => q, page, pageSize, ct);

    public async Task<Result<OrderDto>> GetAsync(Guid id, Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        var order = await LoadOrderAsync().FirstOrDefaultAsync(o => o.Id == id, ct);
        if (order is null) return Result<OrderDto>.NotFound("Order not found");
        if (!isAdmin && order.UserId != userId) return Result<OrderDto>.Forbidden();
        return Result<OrderDto>.Ok(ToDto(order));
    }

    public async Task<Result<OrderDto>> UpdateStatusAsync(Guid id, UpdateOrderStatusDto dto, CancellationToken ct = default)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == id, ct);
        if (order is null) return Result<OrderDto>.NotFound("Order not found");

        if (!Enum.TryParse<OrderStatus>(dto.Status, true, out var status))
            return Result<OrderDto>.Fail("Invalid status");

        var previous = order.Status;
        order.Status = status;
        order.TrackingNumber = dto.TrackingNumber ?? order.TrackingNumber;
        order.UpdatedAt = DateTime.UtcNow;
        if (status == OrderStatus.Shipped && order.ShippedAt is null) order.ShippedAt = DateTime.UtcNow;
        if (status == OrderStatus.Delivered && order.DeliveredAt is null) order.DeliveredAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        var updated = await LoadOrderAsync().FirstAsync(o => o.Id == id, ct);

        if (previous != status)
        {
            var (title, body) = status switch
            {
                OrderStatus.Confirmed => ("Order confirmed", $"Order #{updated.OrderNumber} has been confirmed."),
                OrderStatus.Processing => ("Preparing your order", $"We are preparing order #{updated.OrderNumber}."),
                OrderStatus.Shipped => ("Order shipped", $"Order #{updated.OrderNumber} is on its way."),
                OrderStatus.Delivered => ("Order delivered", $"Order #{updated.OrderNumber} has been delivered."),
                OrderStatus.Cancelled => ("Order cancelled", $"Order #{updated.OrderNumber} was cancelled."),
                OrderStatus.Refunded => ("Order refunded", $"Order #{updated.OrderNumber} has been refunded."),
                _ => (string.Empty, string.Empty),
            };
            if (!string.IsNullOrEmpty(title))
            {
                await _notifications.SendToUserAsync(
                    updated.UserId,
                    title,
                    body,
                    new Dictionary<string, string>
                    {
                        ["orderId"] = updated.Id.ToString(),
                        ["type"] = $"order.{status.ToString().ToLowerInvariant()}",
                    },
                    ct);
            }
        }

        return Result<OrderDto>.Ok(ToDto(updated));
    }

    public async Task<Result> CancelAsync(Guid id, Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        var order = await _db.Orders.Include(o => o.Items).ThenInclude(i => i.Product).FirstOrDefaultAsync(o => o.Id == id, ct);
        if (order is null) return Result.NotFound("Order not found");
        if (!isAdmin && order.UserId != userId) return Result.Fail("Forbidden", 403);
        if (order.Status is OrderStatus.Shipped or OrderStatus.Delivered)
            return Result.Fail("Order cannot be cancelled at this stage");

        foreach (var item in order.Items) item.Product.Stock += item.Quantity;
        order.Status = OrderStatus.Cancelled;
        order.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Result.Ok();
    }

    private async Task<Result<PagedResult<OrderDto>>> PageAsync(Func<IQueryable<Order>, IQueryable<Order>> filter, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var baseQuery = filter(LoadOrderAsync());
        var total = await baseQuery.CountAsync(ct);
        var orders = await baseQuery.OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        return Result<PagedResult<OrderDto>>.Ok(new PagedResult<OrderDto>
        {
            Items = orders.Select(ToDto).ToList(),
            Page = page, PageSize = pageSize, TotalCount = total
        });
    }

    private IQueryable<Order> LoadOrderAsync() =>
        _db.Orders.Include(o => o.Items).Include(o => o.ShippingAddress);

    private static OrderDto ToDto(Order o) => new(
        o.Id, o.OrderNumber, o.Status.ToString(),
        o.Subtotal, o.ShippingFee, o.Tax, o.Total,
        o.TrackingNumber, o.CreatedAt, o.ShippedAt, o.DeliveredAt,
        new AddressSummaryDto(o.ShippingAddress.FullName, o.ShippingAddress.PhoneNumber,
            o.ShippingAddress.Country, o.ShippingAddress.City, o.ShippingAddress.District,
            o.ShippingAddress.Neighborhood, o.ShippingAddress.Street, o.ShippingAddress.Building,
            o.ShippingAddress.Apartment, o.ShippingAddress.PostalCode,
            o.ShippingAddress.Latitude, o.ShippingAddress.Longitude),
        o.Items.Select(i => new OrderItemDto(i.Id, i.ProductId, i.ProductName, i.ProductImageUrl,
            i.Quantity, i.UnitPrice, i.TotalPrice)).ToList()
    );

    private static string GenerateOrderNumber() =>
        $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
}
