using EntityMapper.MinimalSample.Application.DTOs;

namespace EntityMapper.MinimalSample.Application.Interfaces
{
    public interface IUserService
    {
        Task<List<UserLoginDTO>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<UserLoginDTO?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    }
}
