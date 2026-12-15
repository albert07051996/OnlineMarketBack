using OnlineMarket.Application.Common.Models;
using OnlineMarket.Application.DTOs.Analytics;

namespace OnlineMarket.Application.Services;

public interface IAnalyticsService
{
    Task<Result<AnalyticsOverviewDto>> GetOverviewAsync(int days, CancellationToken ct = default);
}
