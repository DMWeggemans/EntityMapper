using EntityMapper.Tests.Models;

namespace EntityMapper.Tests.Repositories;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<User?> FirstOrDefaultByUserNameAsync(string userName, CancellationToken cancellationToken = default);
}
