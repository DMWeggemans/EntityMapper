using Microsoft.EntityFrameworkCore;
using Project.Domain.Entities;
using Project.Domain.Interfaces;
using Project.Infrastructure.Data;

namespace Project.Infrastructure.Repositories;

public sealed class UserRepository(SampleDbContext context) : IUserRepository
{
    public Task<List<User>> GetAllAsync(CancellationToken cancellationToken = default)
        => context.Users.ToListAsync(cancellationToken);

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
        => context.Users.SingleOrDefaultAsync(u => u.Email == email, cancellationToken);
}
