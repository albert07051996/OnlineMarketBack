using Microsoft.EntityFrameworkCore;
using OnlineMarket.Application.Common.Interfaces;
using OnlineMarket.Application.Common.Models;
using OnlineMarket.Application.DTOs.Analytics;
using OnlineMarket.Domain.Enums;

namespace OnlineMarket.Application.Services;

public class AnalyticsService : IAnalyticsService
{
    private readonly IApplicationDbContext _db;
    public AnalyticsService(IApplicationDbContext db) => _db = db;

    public async Task<Result<AnalyticsOverviewDto>> GetOverviewAsync(int days, CancellationToken ct = default)
    {
        if (days is < 1 or > 365) days = 30;
        var since = DateTime.UtcNow.AddDays(-days);

        var orders = _db.Orders.Where(o => !o.IsDeleted && o.CreatedAt >= since);

        var revenueRaw = await orders
            .Where(o => o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Refunded)
            .GroupBy(o => o.CreatedAt.Date)
            .Select(g => new { Date = g.Key, Revenue = g.Sum(o => o.Total), Count = g.Count() })
            .ToListAsync(ct);

        var byDay = revenueRaw.ToDictionary(r => DateOnly.FromDateTime(r.Date));
        var revenue = Enumerable.Range(0, days)
            .Select(i => DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(-(days - 1 - i))))
            .Select(d => byDay.TryGetValue(d, out var v)
                ? new RevenuePointDto(d, v.Revenue, v.Count)
                : new RevenuePointDto(d, 0, 0))
            .ToList();

        var ordersByStatus = await orders
            .GroupBy(o => o.Status)
            .Select(g => new OrdersByStatusDto(g.Key.ToString(), g.Count()))
            .ToListAsync(ct);

        var topProducts = await _db.OrderItems
            .Where(i => !i.Order.IsDeleted && i.Order.CreatedAt >= since
                && i.Order.Status != OrderStatus.Cancelled && i.Order.Status != OrderStatus.Refunded)
            .GroupBy(i => new { i.ProductId, i.ProductName })
            .Select(g => new TopProductDto(
                g.Key.ProductId,
                g.Key.ProductName,
                g.Sum(x => x.Quantity),
                g.Sum(x => x.TotalPrice)))
            .OrderByDescending(x => x.Revenue)
            .Take(10)
            .ToListAsync(ct);

        var topCategories = await _db.OrderItems
            .Where(i => !i.Order.IsDeleted && i.Order.CreatedAt >= since
                && i.Order.Status != OrderStatus.Cancelled && i.Order.Status != OrderStatus.Refunded)
            .GroupBy(i => new { i.Product.CategoryId, i.Product.Category.Name })
            .Select(g => new TopCategoryDto(
                g.Key.CategoryId,
                g.Key.Name,
                g.Count(),
                g.Sum(x => x.TotalPrice)))
            .OrderByDescending(x => x.Revenue)
            .Take(8)
            .ToListAsync(ct);

        var recent = await orders
            .OrderByDescending(o => o.CreatedAt)
            .Take(10)
            .Select(o => new RecentOrderDto(
                o.Id,
                o.OrderNumber,
                o.Status.ToString(),
                o.Total,
                o.User.FirstName + " " + o.User.LastName,
                o.CreatedAt))
            .ToListAsync(ct);

        var paidOrders = await orders
            .Where(o => o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Refunded)
            .Select(o => o.Total)
            .ToListAsync(ct);
        var avgOrder = paidOrders.Count == 0 ? 0 : Math.Round(paidOrders.Average(), 2);

        var newUsers = await _db.Users.CountAsync(u => !u.IsDeleted && u.CreatedAt >= since, ct);

        return Result<AnalyticsOverviewDto>.Ok(new AnalyticsOverviewDto(
            revenue, ordersByStatus, topProducts, topCategories, recent, avgOrder, newUsers));
    }
}
