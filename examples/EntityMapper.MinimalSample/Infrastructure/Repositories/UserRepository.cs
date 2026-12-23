using Microsoft.EntityFrameworkCore;
using EntityMapper.MinimalSample.Domain.Interfaces;
using EntityMapper.MinimalSample.Domain.Entities;
using EntityMapper.MinimalSample.Infrastructure.Persistence;

namespace EntityMapper.MinimalSample.Infrastructure.Repositories;

public sealed class UserRepository(ApplicationDBContext context) : Repository<User>(context), IUserRepository
{
    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
        => await Set.SingleOrDefaultAsync(user => user.Email == email, cancellationToken);
}
