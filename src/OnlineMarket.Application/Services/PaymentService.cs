using Microsoft.EntityFrameworkCore;
using OnlineMarket.Application.Common.Interfaces;
using OnlineMarket.Application.Common.Models;
using OnlineMarket.Application.DTOs.Payments;
using OnlineMarket.Domain.Enums;

namespace OnlineMarket.Application.Services;

public class PaymentService : IPaymentService
{
    private readonly IApplicationDbContext _db;
    private readonly IEnumerable<IPaymentProvider> _providers;

    public PaymentService(IApplicationDbContext db, IEnumerable<IPaymentProvider> providers)
    {
        _db = db;
        _providers = providers;
    }

    public async Task<Result<PaymentIntentDto>> CreateIntentAsync(Guid orderId, Guid userId, bool isAdmin, string? provider, CancellationToken ct = default)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == orderId && !o.IsDeleted, ct);
        if (order is null) return Result<PaymentIntentDto>.NotFound("Order not found");
        if (!isAdmin && order.UserId != userId) return Result<PaymentIntentDto>.Forbidden();
        if (order.PaymentStatus == PaymentStatus.Paid)
            return Result<PaymentIntentDto>.Fail("Order is already paid", 409);
        if (order.Status is OrderStatus.Cancelled or OrderStatus.Refunded)
            return Result<PaymentIntentDto>.Fail("Order cannot be paid", 409);

        var name = string.IsNullOrWhiteSpace(provider) ? "mock" : provider.ToLowerInvariant();
        var impl = _providers.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (impl is null) return Result<PaymentIntentDto>.Fail($"Unsupported payment provider: {name}");

        var intent = await impl.CreateIntentAsync(order.Id, order.Total, "GEL", ct);

        order.PaymentStatus = PaymentStatus.Pending;
        order.PaymentProvider = intent.Provider;
        order.PaymentReference = intent.Reference;
        order.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Result<PaymentIntentDto>.Created(intent);
    }

    public async Task<Result<PaymentStatusDto>> GetStatusAsync(Guid orderId, Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == orderId && !o.IsDeleted, ct);
        if (order is null) return Result<PaymentStatusDto>.NotFound("Order not found");
        if (!isAdmin && order.UserId != userId) return Result<PaymentStatusDto>.Forbidden();
        return Result<PaymentStatusDto>.Ok(new PaymentStatusDto(
            order.Id, order.OrderNumber, order.PaymentStatus.ToString(),
            order.PaymentProvider, order.PaymentReference, order.PaidAt));
    }

    public async Task<Result<PaymentStatusDto>> HandleWebhookAsync(PaymentWebhookDto dto, CancellationToken ct = default)
    {
        var impl = _providers.FirstOrDefault(p => p.Name.Equals(dto.Provider, StringComparison.OrdinalIgnoreCase));
        if (impl is null) return Result<PaymentStatusDto>.Fail("Unknown provider");
        if (!impl.VerifyWebhook(dto)) return Result<PaymentStatusDto>.Fail("Invalid signature", 401);

        var order = await _db.Orders.FirstOrDefaultAsync(
            o => o.PaymentReference == dto.Reference && o.PaymentProvider == impl.Name, ct);
        if (order is null) return Result<PaymentStatusDto>.NotFound("Order not found for reference");

        switch (dto.Status.ToLowerInvariant())
        {
            case "paid":
            case "succeeded":
                if (order.PaymentStatus != PaymentStatus.Paid)
                {
                    order.PaymentStatus = PaymentStatus.Paid;
                    order.PaidAt = DateTime.UtcNow;
                    if (order.Status == OrderStatus.Pending)
                        order.Status = OrderStatus.Confirmed;
                }
                break;
            case "failed":
            case "canceled":
            case "cancelled":
                order.PaymentStatus = PaymentStatus.Failed;
                break;
            case "refunded":
                order.PaymentStatus = PaymentStatus.Refunded;
                order.Status = OrderStatus.Refunded;
                break;
        }
        order.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Result<PaymentStatusDto>.Ok(new PaymentStatusDto(
            order.Id, order.OrderNumber, order.PaymentStatus.ToString(),
            order.PaymentProvider, order.PaymentReference, order.PaidAt));
    }
}

public class MockPaymentProvider : IPaymentProvider
{
    public string Name => "mock";

    public Task<PaymentIntentDto> CreateIntentAsync(Guid orderId, decimal amount, string currency, CancellationToken ct = default)
    {
        var reference = $"mock_{orderId:N}_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
        return Task.FromResult(new PaymentIntentDto(
            Provider: Name,
            Reference: reference,
            Status: "pending",
            Amount: amount,
            Currency: currency,
            ClientSecret: $"mock_secret_{reference}",
            RedirectUrl: null));
    }

    public bool VerifyWebhook(PaymentWebhookDto dto) => true;
}
