using DriveFlow.Identity.Domain;

namespace DriveFlow.Identity.Application.Abstractions;

public interface IPasswordHasher
{
    string HashPassword(string password);

    bool VerifyPassword(AppUser user, string password);
}
