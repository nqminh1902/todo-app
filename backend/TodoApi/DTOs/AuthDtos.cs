using System.ComponentModel.DataAnnotations;

namespace TodoApi.DTOs;

public record RegisterRequest(
    [Required, EmailAddress, MaxLength(255)] string Email,
    [Required, MinLength(2), MaxLength(120)] string FullName,
    [Required, MinLength(8), MaxLength(128)] string Password
);

public record LoginRequest(
    [Required, EmailAddress, MaxLength(255)] string Email,
    [Required, MinLength(1), MaxLength(128)] string Password
);

public record UserResponse(
    Guid Id,
    string Email,
    string FullName,
    DateTimeOffset CreatedAt
);

public record AuthResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    UserResponse User
);
