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
    // 10 is the OWASP minimum for bcrypt. Each +1 doubles CPU time, which costs seconds per login
    // on a 0.1 CPU free instance. Raise it when running on a bigger instance: hashes migrate on login.
    public const int PasswordWorkFactor = 10;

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
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: PasswordWorkFactor),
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

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, ct);

        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return new(AuthResultStatus.InvalidCredentials, ErrorMessage: "Email hoặc mật khẩu không đúng.");
        }

        if (int.Parse(BCrypt.Net.BCrypt.InterrogateHash(user.PasswordHash).WorkFactor) != PasswordWorkFactor)
        {
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: PasswordWorkFactor);
            await db.SaveChangesAsync(ct);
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
