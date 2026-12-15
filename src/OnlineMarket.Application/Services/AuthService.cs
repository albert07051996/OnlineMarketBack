using Microsoft.EntityFrameworkCore;
using OnlineMarket.Application.Common.Interfaces;
using OnlineMarket.Application.Common.Models;
using OnlineMarket.Application.DTOs.Auth;
using OnlineMarket.Domain.Entities;

namespace OnlineMarket.Application.Services;

public class AuthService : IAuthService
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenService _jwt;

    public AuthService(IApplicationDbContext db, IPasswordHasher hasher, IJwtTokenService jwt)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
    }

    public async Task<Result<AuthResponseDto>> RegisterAsync(RegisterDto dto, CancellationToken ct = default)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            return Result<AuthResponseDto>.Fail("Email already registered", 409);

        var user = new User
        {
            Email = email,
            PasswordHash = _hasher.Hash(dto.Password),
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            PhoneNumber = dto.PhoneNumber
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        return Result<AuthResponseDto>.Created(await BuildResponseAsync(user, ct));
    }

    public async Task<Result<AuthResponseDto>> LoginAsync(LoginDto dto, CancellationToken ct = default)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user is null || !_hasher.Verify(dto.Password, user.PasswordHash))
            return Result<AuthResponseDto>.Unauthorized("Invalid credentials");

        return Result<AuthResponseDto>.Ok(await BuildResponseAsync(user, ct));
    }

    public async Task<Result<AuthResponseDto>> RefreshAsync(RefreshTokenDto dto, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.RefreshToken == dto.RefreshToken, ct);
        if (user is null || user.RefreshTokenExpiresAt < DateTime.UtcNow)
            return Result<AuthResponseDto>.Unauthorized("Invalid refresh token");

        return Result<AuthResponseDto>.Ok(await BuildResponseAsync(user, ct));
    }

    public async Task<Result> LogoutAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) return Result.NotFound("User not found");

        user.RefreshToken = null;
        user.RefreshTokenExpiresAt = null;
        await _db.SaveChangesAsync(ct);
        return Result.Ok();
    }

    private async Task<AuthResponseDto> BuildResponseAsync(User user, CancellationToken ct)
    {
        var tokens = _jwt.GenerateTokens(user);
        user.RefreshToken = tokens.RefreshToken;
        user.RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(7);
        await _db.SaveChangesAsync(ct);

        return new AuthResponseDto(
            user.Id, user.Email, user.FirstName, user.LastName,
            user.Role.ToString(),
            tokens.AccessToken, tokens.RefreshToken, tokens.AccessExpiresAt
        );
    }
}
