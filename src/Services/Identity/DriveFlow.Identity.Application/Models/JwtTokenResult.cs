namespace DriveFlow.Identity.Application.Models;

public sealed record JwtTokenResult(string AccessToken, DateTime ExpiresAtUtc);
