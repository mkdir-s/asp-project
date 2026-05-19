using System.Security.Claims;
using DriveFlow.Identity.Application.Models;
using DriveFlow.Identity.Application.Services;
using DriveFlow.Identity.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DriveFlow.Identity.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IConfiguration _configuration;

    public AuthController(IAuthService authService, IConfiguration configuration)
    {
        _authService = authService;
        _configuration = configuration;
    }

    /// <summary>
    /// Registers an administrator through a hidden setup route protected by a server-side setup key.
    /// </summary>
    /// <param name="setupKey">Secret setup key from configuration.</param>
    /// <param name="request">Admin registration payload.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>JWT token and created admin profile.</returns>
    [HttpPost("admin-registration/{setupKey}")]
    [AllowAnonymous]
    [ApiExplorerSettings(IgnoreApi = true)]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AuthResponse>> RegisterAdminBySetupKey(
        string setupKey,
        RegisterUserRequest request,
        CancellationToken cancellationToken)
    {
        var configuredSetupKey = _configuration["AdminRegistration:SetupKey"];
        if (string.IsNullOrWhiteSpace(configuredSetupKey) || setupKey != configuredSetupKey)
        {
            return NotFound();
        }

        try
        {
            var response = await _authService.RegisterAdminAsync(request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, response);
        }
        catch (ArgumentException exception)
        {
            return Problem(exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException exception)
        {
            return Problem(exception.Message, statusCode: StatusCodes.Status409Conflict);
        }
    }

    /// <summary>
    /// Registers a regular user and returns a JWT access token.
    /// </summary>
    /// <param name="request">Registration payload.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>JWT token and user profile.</returns>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterUserRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _authService.RegisterUserAsync(request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, response);
        }
        catch (ArgumentException exception)
        {
            return Problem(exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException exception)
        {
            return Problem(exception.Message, statusCode: StatusCodes.Status409Conflict);
        }
    }

    /// <summary>
    /// Authenticates a user and returns a JWT access token.
    /// </summary>
    /// <param name="request">Login credentials.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>JWT token and user profile.</returns>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _authService.LoginAsync(request, cancellationToken));
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
        catch (ArgumentException)
        {
            return Unauthorized();
        }
    }

    /// <summary>
    /// Creates another administrator account. Requires the Admin role.
    /// </summary>
    /// <param name="request">Admin registration payload.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>JWT token and created admin profile.</returns>
    [HttpPost("admins")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AuthResponse>> RegisterAdmin(RegisterUserRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _authService.RegisterAdminAsync(request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, response);
        }
        catch (ArgumentException exception)
        {
            return Problem(exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException exception)
        {
            return Problem(exception.Message, statusCode: StatusCodes.Status409Conflict);
        }
    }

    /// <summary>
    /// Returns the current authenticated user from JWT claims.
    /// </summary>
    /// <returns>Current user profile from token claims.</returns>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<UserDto> Me()
    {
        var id = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        var fullName = User.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
        var roleValue = User.FindFirstValue(ClaimTypes.Role) ?? UserRole.User.ToString();
        var role = Enum.TryParse<UserRole>(roleValue, out var parsedRole) ? parsedRole : UserRole.User;

        return Ok(new UserDto(id, email, fullName, role));
    }
}
