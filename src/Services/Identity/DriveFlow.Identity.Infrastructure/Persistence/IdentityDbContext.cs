using DriveFlow.Identity.Domain;
using Microsoft.EntityFrameworkCore;

namespace DriveFlow.Identity.Infrastructure.Persistence;

public sealed class IdentityDbContext : DbContext
{
    public IdentityDbContext(DbContextOptions<IdentityDbContext> options)
        : base(options)
    {
    }

    public DbSet<AppUser> Users => Set<AppUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(builder =>
        {
            builder.ToTable("users");
            builder.HasKey(user => user.Id);
            builder.Property(user => user.Email).HasMaxLength(160).IsRequired();
            builder.Property(user => user.FullName).HasMaxLength(160).IsRequired();
            builder.Property(user => user.PasswordHash).HasMaxLength(512).IsRequired();
            builder.Property(user => user.Role).HasConversion<string>().HasMaxLength(32);
            builder.HasIndex(user => user.Email).IsUnique();
        });
    }
}
