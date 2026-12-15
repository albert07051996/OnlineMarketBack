using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OnlineMarket.Application.Common.Interfaces;
using OnlineMarket.Application.Common.Models;
using OnlineMarket.Domain.Enums;

namespace OnlineMarket.API.Common;

[ApiController]
[Route("api/[controller]")]
public abstract class ApiControllerBase : ControllerBase
{
    protected Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

    protected bool IsAdmin =>
        string.Equals(User.FindFirstValue(ClaimTypes.Role), nameof(UserRole.Admin), StringComparison.OrdinalIgnoreCase);

    protected bool IsSellerOrAdmin
    {
        get
        {
            var role = User.FindFirstValue(ClaimTypes.Role);
            return string.Equals(role, nameof(UserRole.Admin), StringComparison.OrdinalIgnoreCase)
                || string.Equals(role, nameof(UserRole.Seller), StringComparison.OrdinalIgnoreCase);
        }
    }

    protected IActionResult FromResult<T>(Result<T> result)
    {
        if (result.Success) return StatusCode(result.StatusCode, result.Data);
        return StatusCode(result.StatusCode, new { error = result.Error });
    }

    protected IActionResult FromResult(Result result)
    {
        if (result.Success) return StatusCode(result.StatusCode);
        return StatusCode(result.StatusCode, new { error = result.Error });
    }

    protected static ImageUploadRequest ToImage(IFormFile file) =>
        new(file.OpenReadStream(), file.FileName, file.ContentType);
}
