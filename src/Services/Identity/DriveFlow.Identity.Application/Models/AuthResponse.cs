namespace DriveFlow.Identity.Application.Models;

public sealed record AuthResponse(string AccessToken, DateTime ExpiresAtUtc, UserDto User);
