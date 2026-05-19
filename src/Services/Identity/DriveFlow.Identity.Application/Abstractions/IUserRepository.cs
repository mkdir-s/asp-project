using DriveFlow.Identity.Domain;

namespace DriveFlow.Identity.Application.Abstractions;

public interface IUserRepository
{
    Task<AppUser?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);

    Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);

    Task AddAsync(AppUser user, CancellationToken cancellationToken);
}
