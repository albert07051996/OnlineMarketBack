using OnlineMarket.Application.Common.Models;
using OnlineMarket.Application.DTOs.Notifications;

namespace OnlineMarket.Application.Services;

public interface INotificationService
{
    Task<Result> RegisterDeviceAsync(Guid userId, RegisterDeviceDto dto, CancellationToken ct = default);
    Task<Result> UnregisterDeviceAsync(Guid userId, UnregisterDeviceDto dto, CancellationToken ct = default);
    Task SendToUserAsync(Guid userId, string title, string body, Dictionary<string, string>? data = null, CancellationToken ct = default);
}

public interface IPushSender
{
    Task SendAsync(IReadOnlyList<PushMessage> messages, CancellationToken ct = default);
}

public record PushMessage(string Token, string Title, string Body, Dictionary<string, string>? Data);
