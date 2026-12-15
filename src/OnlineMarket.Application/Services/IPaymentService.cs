using OnlineMarket.Application.Common.Models;
using OnlineMarket.Application.DTOs.Payments;

namespace OnlineMarket.Application.Services;

public interface IPaymentService
{
    Task<Result<PaymentIntentDto>> CreateIntentAsync(Guid orderId, Guid userId, bool isAdmin, string? provider, CancellationToken ct = default);
    Task<Result<PaymentStatusDto>> GetStatusAsync(Guid orderId, Guid userId, bool isAdmin, CancellationToken ct = default);
    Task<Result<PaymentStatusDto>> HandleWebhookAsync(PaymentWebhookDto dto, CancellationToken ct = default);
}

public interface IPaymentProvider
{
    string Name { get; }
    Task<PaymentIntentDto> CreateIntentAsync(Guid orderId, decimal amount, string currency, CancellationToken ct = default);
    bool VerifyWebhook(PaymentWebhookDto dto);
}
