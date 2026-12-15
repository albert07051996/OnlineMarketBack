using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineMarket.API.Common;
using OnlineMarket.Application.DTOs.Users;
using OnlineMarket.Application.Services;
using OnlineMarket.Domain.Enums;

namespace OnlineMarket.API.Controllers;

[Authorize]
public class UsersController : ApiControllerBase
{
    private readonly IUserService _users;
    public UsersController(IUserService users) => _users = users;

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => FromResult(await _users.ListUsersAsync(search, page, pageSize, ct));

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPut("{id:guid}/role")]
    public async Task<IActionResult> UpdateRole(Guid id, UpdateUserRoleDto dto, CancellationToken ct)
        => FromResult(await _users.UpdateUserRoleAsync(id, dto, ct));

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpGet("stats")]
    public async Task<IActionResult> Stats(CancellationToken ct)
        => FromResult(await _users.GetDashboardStatsAsync(ct));

    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
        => FromResult(await _users.GetProfileAsync(CurrentUserId, ct));

    [HttpPut("me")]
    public async Task<IActionResult> UpdateMe(UpdateProfileDto dto, CancellationToken ct)
        => FromResult(await _users.UpdateProfileAsync(CurrentUserId, dto, ct));

    [HttpPost("me/avatar")]
    public async Task<IActionResult> UpdateAvatar(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest(new { error = "No file uploaded" });
        return FromResult(await _users.UpdateAvatarAsync(CurrentUserId, ToImage(file), ct));
    }

    [HttpGet("me/addresses")]
    public async Task<IActionResult> Addresses(CancellationToken ct)
        => FromResult(await _users.ListAddressesAsync(CurrentUserId, ct));

    [HttpPost("me/addresses")]
    public async Task<IActionResult> AddAddress(CreateAddressDto dto, CancellationToken ct)
        => FromResult(await _users.AddAddressAsync(CurrentUserId, dto, ct));

    [HttpDelete("me/addresses/{id:guid}")]
    public async Task<IActionResult> DeleteAddress(Guid id, CancellationToken ct)
        => FromResult(await _users.DeleteAddressAsync(CurrentUserId, id, ct));
}
