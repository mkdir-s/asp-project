namespace DriveFlow.Identity.Application.Models;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "DriveFlow.Identity";
    public string Audience { get; set; } = "DriveFlow.Api";
    public string Secret { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 120;
}
