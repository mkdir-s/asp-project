using DriveFlow.Identity.Application.Abstractions;
using DriveFlow.Identity.Domain;
using DriveFlow.Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DriveFlow.Identity.Api;

public static class IdentitySeedData
{
    public static async Task SeedAsync(IServiceProvider serviceProvider, IConfiguration configuration)
    {
        var dbContext = serviceProvider.GetRequiredService<IdentityDbContext>();
        if (await dbContext.Users.AnyAsync(user => user.Role == UserRole.Admin))
        {
            return;
        }

        var email = configuration["SeedAdmin:Email"] ?? "admin@driveflow.local";
        var fullName = configuration["SeedAdmin:FullName"] ?? "DriveFlow Admin";
        var password = configuration["SeedAdmin:Password"] ?? "Admin123!";

        var hasher = serviceProvider.GetRequiredService<IPasswordHasher>();
        var admin = AppUser.Create(email, fullName, hasher.HashPassword(password), UserRole.Admin);
        await dbContext.Users.AddAsync(admin);
        await dbContext.SaveChangesAsync();
    }
}
