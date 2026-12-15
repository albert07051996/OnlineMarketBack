using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OnlineMarket.Application.Common.Interfaces;
using OnlineMarket.Application.Common.Models;
using OnlineMarket.Application.DTOs.Notifications;
using OnlineMarket.Domain.Entities;

namespace OnlineMarket.Application.Services;

public class NotificationService : INotificationService
{
    private readonly IApplicationDbContext _db;
    private readonly IPushSender _sender;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(IApplicationDbContext db, IPushSender sender, ILogger<NotificationService> logger)
    {
        _db = db;
        _sender = sender;
        _logger = logger;
    }

    public async Task<Result> RegisterDeviceAsync(Guid userId, RegisterDeviceDto dto, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Token)) return Result.Fail("Token required");

        var platform = (dto.Platform ?? string.Empty).ToLowerInvariant();
        if (platform is not ("ios" or "android" or "web"))
            return Result.Fail("Invalid platform");

        var existing = await _db.DeviceTokens.FirstOrDefaultAsync(d => d.Token == dto.Token, ct);
        if (existing is null)
        {
            _db.DeviceTokens.Add(new DeviceToken
            {
                UserId = userId,
                Token = dto.Token,
                Platform = platform,
                LastSeenAt = DateTime.UtcNow,
            });
        }
        else
        {
            existing.UserId = userId;
            existing.Platform = platform;
            existing.LastSeenAt = DateTime.UtcNow;
            existing.IsDeleted = false;
        }
        await _db.SaveChangesAsync(ct);
        return Result.Ok();
    }

    public async Task<Result> UnregisterDeviceAsync(Guid userId, UnregisterDeviceDto dto, CancellationToken ct = default)
    {
        var token = await _db.DeviceTokens.FirstOrDefaultAsync(d => d.Token == dto.Token && d.UserId == userId, ct);
        if (token is null) return Result.Ok();
        token.IsDeleted = true;
        await _db.SaveChangesAsync(ct);
        return Result.Ok();
    }

    public async Task SendToUserAsync(Guid userId, string title, string body, Dictionary<string, string>? data = null, CancellationToken ct = default)
    {
        var tokens = await _db.DeviceTokens
            .Where(d => d.UserId == userId && !d.IsDeleted)
            .Select(d => d.Token)
            .ToListAsync(ct);

        if (tokens.Count == 0) return;

        var messages = tokens.Select(t => new PushMessage(t, title, body, data)).ToList();
        try
        {
            await _sender.SendAsync(messages, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Push send failed for user {UserId} ({Count} tokens)", userId, tokens.Count);
        }
    }
}
