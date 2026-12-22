using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Models;

namespace TodoApi.Services;

public enum AuthResultStatus
{
    Success,
    EmailAlreadyExists,
    InvalidCredentials,
    NotFound
}

public record AuthResult<T>(AuthResultStatus Status, T? Data = default, string? ErrorMessage = null);

public interface IAuthService
{
    Task<AuthResult<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResult<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<AuthResult<UserResponse>> GetCurrentUserAsync(Guid userId, CancellationToken ct = default);
}

public class AuthService(AppDbContext db, IJwtTokenService jwtTokenService) : IAuthService
{
    public async Task<AuthResult<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var fullName = request.FullName.Trim();

        var exists = await db.Users.AnyAsync(u => u.Email == normalizedEmail, ct);
        if (exists)
        {
            return new(AuthResultStatus.EmailAlreadyExists, ErrorMessage: "Email này đã được đăng ký.");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = normalizedEmail,
            FullName = fullName,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: 11),
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        var (token, expiresAt) = jwtTokenService.CreateToken(user);
        var response = new AuthResponse(token, expiresAt, ToUserResponse(user));
        return new(AuthResultStatus.Success, response);
    }

    public async Task<AuthResult<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var user = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, ct);

        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return new(AuthResultStatus.InvalidCredentials, ErrorMessage: "Email hoặc mật khẩu không đúng.");
        }

        var (token, expiresAt) = jwtTokenService.CreateToken(user);
        var response = new AuthResponse(token, expiresAt, ToUserResponse(user));
        return new(AuthResultStatus.Success, response);
    }

    public async Task<AuthResult<UserResponse>> GetCurrentUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

        if (user is null)
        {
            return new(AuthResultStatus.NotFound, ErrorMessage: "Không tìm thấy người dùng.");
        }

        return new(AuthResultStatus.Success, ToUserResponse(user));
    }

    private static UserResponse ToUserResponse(User user) =>
        new(user.Id, user.Email, user.FullName, user.CreatedAt);
}
