using DriveFlow.Identity.Application.Abstractions;
using DriveFlow.Identity.Application.Models;
using DriveFlow.Identity.Domain;

namespace DriveFlow.Identity.Application.Services;

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IIdentityUnitOfWork _unitOfWork;

    public AuthService(
        IUserRepository users,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        IIdentityUnitOfWork unitOfWork)
    {
        _users = users;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _unitOfWork = unitOfWork;
    }

    public Task<AuthResponse> RegisterUserAsync(RegisterUserRequest request, CancellationToken cancellationToken)
    {
        return RegisterAsync(request, UserRole.User, cancellationToken);
    }

    public Task<AuthResponse> RegisterAdminAsync(RegisterUserRequest request, CancellationToken cancellationToken)
    {
        return RegisterAsync(request, UserRole.Admin, cancellationToken);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var normalizedEmail = AppUser.NormalizeEmail(request.Email);
        var user = await _users.GetByEmailAsync(normalizedEmail, cancellationToken);
        if (user is null || !_passwordHasher.VerifyPassword(user, request.Password))
        {
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        return CreateAuthResponse(user);
    }

    private async Task<AuthResponse> RegisterAsync(RegisterUserRequest request, UserRole role, CancellationToken cancellationToken)
    {
        ValidatePassword(request.Password);

        var normalizedEmail = AppUser.NormalizeEmail(request.Email);
        if (await _users.ExistsByEmailAsync(normalizedEmail, cancellationToken))
        {
            throw new InvalidOperationException("User with this email already exists.");
        }

        var passwordHash = _passwordHasher.HashPassword(request.Password);
        var user = AppUser.Create(normalizedEmail, request.FullName, passwordHash, role);

        await _users.AddAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CreateAuthResponse(user);
    }

    private AuthResponse CreateAuthResponse(AppUser user)
    {
        var token = _jwtTokenGenerator.Generate(user);
        return new AuthResponse(
            token.AccessToken,
            token.ExpiresAtUtc,
            new UserDto(user.Id, user.Email, user.FullName, user.Role));
    }

    private static void ValidatePassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
        {
            throw new ArgumentException("Password must contain at least 8 characters.", nameof(password));
        }
    }
}
