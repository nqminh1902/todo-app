namespace TodoApi.Services;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "TodoApi";
    public string Audience { get; set; } = "TodoApp";
    public int ExpiryMinutes { get; set; } = 1440; // 24 hours
}
