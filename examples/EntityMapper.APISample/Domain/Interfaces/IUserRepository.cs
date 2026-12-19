using EntityMapper.APISample.Domain.Entities;

namespace EntityMapper.APISample.Domain.Interfaces;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
}
