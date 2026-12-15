namespace OnlineMarket.Application.DTOs.Payments;

public record PaymentIntentDto(
    string Provider,
    string Reference,
    string Status,
    decimal Amount,
    string Currency,
    string? ClientSecret,
    string? RedirectUrl
);

public record PaymentWebhookDto(
    string Provider,
    string Reference,
    string Status,
    string? Signature
);

public record PaymentStatusDto(
    Guid OrderId,
    string OrderNumber,
    string PaymentStatus,
    string? PaymentProvider,
    string? PaymentReference,
    DateTime? PaidAt
);
