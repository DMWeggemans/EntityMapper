using EntityMapper.Tests.Data;
using EntityMapper.Tests.Models;
using Microsoft.EntityFrameworkCore;

namespace EntityMapper.Tests.Repositories;

public sealed class UserRepository(TestDbContext context) : IUserRepository
{
    public Task<List<User>> GetAllAsync(CancellationToken cancellationToken = default)
        => context.Users.ToListAsync(cancellationToken);

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
        => context.Users.SingleOrDefaultAsync(u => u.Email == email, cancellationToken);

    public Task<User?> FirstOrDefaultByUserNameAsync(string userName, CancellationToken cancellationToken = default)
        => context.Users.Where(u => u.UserName == userName).FirstOrDefaultAsync(cancellationToken);
}
