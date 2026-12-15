using OnlineMarket.Domain.Entities;

namespace OnlineMarket.Application.Common.Interfaces;

public record TokenPair(string AccessToken, string RefreshToken, DateTime AccessExpiresAt);

public interface IJwtTokenService
{
    TokenPair GenerateTokens(User user);
    string GenerateRefreshToken();
}
