using EntityMapper.MinimalSample.Domain.Entities;

namespace EntityMapper.MinimalSample.Domain.Interfaces
{
    public interface IUserRepository : IRepository<User>
    {
        Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    }
}