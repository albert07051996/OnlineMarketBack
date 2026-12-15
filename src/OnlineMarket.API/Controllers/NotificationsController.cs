using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineMarket.API.Common;
using OnlineMarket.Application.DTOs.Notifications;
using OnlineMarket.Application.Services;

namespace OnlineMarket.API.Controllers;

[Authorize]
public class NotificationsController : ApiControllerBase
{
    private readonly INotificationService _notifications;
    public NotificationsController(INotificationService notifications) => _notifications = notifications;

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDeviceDto dto, CancellationToken ct) =>
        FromResult(await _notifications.RegisterDeviceAsync(CurrentUserId, dto, ct));

    [HttpPost("unregister")]
    public async Task<IActionResult> Unregister([FromBody] UnregisterDeviceDto dto, CancellationToken ct) =>
        FromResult(await _notifications.UnregisterDeviceAsync(CurrentUserId, dto, ct));
}
