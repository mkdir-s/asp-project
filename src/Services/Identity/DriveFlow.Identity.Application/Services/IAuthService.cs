using DriveFlow.Identity.Application.Models;

namespace DriveFlow.Identity.Application.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterUserAsync(RegisterUserRequest request, CancellationToken cancellationToken);

    Task<AuthResponse> RegisterAdminAsync(RegisterUserRequest request, CancellationToken cancellationToken);

    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
}
