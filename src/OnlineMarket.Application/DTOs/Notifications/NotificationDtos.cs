namespace OnlineMarket.Application.DTOs.Notifications;

public record RegisterDeviceDto(string Token, string Platform);

public record UnregisterDeviceDto(string Token);
