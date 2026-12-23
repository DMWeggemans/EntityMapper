using EntityMapper.Tests.Models;
using Microsoft.EntityFrameworkCore;

namespace EntityMapper.Tests.Data;

public sealed class TestDbContext(DbContextOptions<TestDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
}
