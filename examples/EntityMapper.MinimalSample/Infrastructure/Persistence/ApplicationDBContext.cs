using EntityMapper.MinimalSample.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EntityMapper.MinimalSample.Infrastructure.Persistence;

public sealed class ApplicationDBContext(DbContextOptions<ApplicationDBContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<User>(options =>
        {
            options.HasMany(u => u.RefreshTokens)
                .WithOne(rt => rt.User)
                .HasForeignKey(rt => rt.UserId);
        });

        base.OnModelCreating(builder);
    }
}
