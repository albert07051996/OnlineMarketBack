using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OnlineMarket.API.Common;
using OnlineMarket.Application.DTOs.Auth;
using OnlineMarket.Application.Services;

namespace OnlineMarket.API.Controllers;

[EnableRateLimiting("auth")]
public class AuthController : ApiControllerBase
{
    private readonly IAuthService _auth;
    public AuthController(IAuthService auth) => _auth = auth;

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto, CancellationToken ct)
        => FromResult(await _auth.RegisterAsync(dto, ct));

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto, CancellationToken ct)
        => FromResult(await _auth.LoginAsync(dto, ct));

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(RefreshTokenDto dto, CancellationToken ct)
        => FromResult(await _auth.RefreshAsync(dto, ct));

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
        => FromResult(await _auth.LogoutAsync(CurrentUserId, ct));
}
