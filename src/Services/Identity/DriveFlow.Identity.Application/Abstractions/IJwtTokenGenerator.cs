using DriveFlow.Identity.Application.Models;
using DriveFlow.Identity.Domain;

namespace DriveFlow.Identity.Application.Abstractions;

public interface IJwtTokenGenerator
{
    JwtTokenResult Generate(AppUser user);
}
