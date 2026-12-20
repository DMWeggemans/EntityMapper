using EntityMapper.APISample.Infrastructure.Persistence;
using EntityMapper.APISample.Domain.Interfaces;
using EntityMapper.APISample.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EntityMapper.APISample.Infrastructure.Repositories
{
    public sealed class UserRepository(ApplicationDBContext context) : Repository<User>(context), IUserRepository
    {
        public async Task<List<User>> GetAllWithRefreshTokensAsync(CancellationToken cancellationToken = default)
            => await Set.Include(u => u.RefreshTokens)
                .ToListAsync(cancellationToken);

        public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
            => await Set.SingleOrDefaultAsync(user => user.Email == email, cancellationToken);
    }
}
