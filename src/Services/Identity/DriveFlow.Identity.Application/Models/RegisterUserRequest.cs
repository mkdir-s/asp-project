namespace DriveFlow.Identity.Application.Models;

public sealed record RegisterUserRequest(string Email, string FullName, string Password);
