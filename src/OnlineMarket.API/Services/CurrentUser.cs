using System.Security.Claims;
using OnlineMarket.Application.Common.Interfaces;
using OnlineMarket.Domain.Enums;

namespace OnlineMarket.API.Services;

public class CurrentUser : ICurrentUser
{
    public CurrentUser(IHttpContextAccessor accessor)
    {
        var principal = accessor.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true) return;

        IsAuthenticated = true;
        var idClaim = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (Guid.TryParse(idClaim, out var id)) UserId = id;
        Email = principal.FindFirstValue(ClaimTypes.Email);

        var roleClaim = principal.FindFirstValue(ClaimTypes.Role);
        if (Enum.TryParse<UserRole>(roleClaim, true, out var role)) Role = role;
    }

    public Guid? UserId { get; }
    public string? Email { get; }
    public UserRole? Role { get; }
    public bool IsAuthenticated { get; }
}
