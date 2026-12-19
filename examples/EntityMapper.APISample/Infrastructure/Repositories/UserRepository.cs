using EntityMapper.APISample.Domain.Entities;
using EntityMapper.APISample.Domain.Interfaces;
using EntityMapper.APISample.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EntityMapper.APISample.Infrastructure.Repositories;

public sealed class UserRepository : Repository<User>, IUserRepository
{
    public UserRepository(SampleDbContext context) : base(context)
    {
    }

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
        => Context.Users.SingleOrDefaultAsync(user => user.Email == email, cancellationToken);
}
