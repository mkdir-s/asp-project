using DriveFlow.Identity.Domain;

namespace DriveFlow.Identity.Application.Models;

public sealed record UserDto(Guid Id, string Email, string FullName, UserRole Role);
