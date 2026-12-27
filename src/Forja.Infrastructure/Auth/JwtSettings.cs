namespace Forja.Infrastructure.Auth;

public class JwtSettings
{
    public const string SectionName = "Jwt";
    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = "Forja";
    public string Audience { get; set; } = "Forja";
    public int ExpirationHours { get; set; } = 12;
}
