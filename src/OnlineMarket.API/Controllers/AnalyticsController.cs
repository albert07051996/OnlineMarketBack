using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineMarket.API.Common;
using OnlineMarket.Application.Services;
using OnlineMarket.Domain.Enums;

namespace OnlineMarket.API.Controllers;

[Authorize(Roles = nameof(UserRole.Admin))]
public class AnalyticsController : ApiControllerBase
{
    private readonly IAnalyticsService _analytics;
    public AnalyticsController(IAnalyticsService analytics) => _analytics = analytics;

    [HttpGet("overview")]
    public async Task<IActionResult> Overview([FromQuery] int days = 30, CancellationToken ct = default)
        => FromResult(await _analytics.GetOverviewAsync(days, ct));
}
