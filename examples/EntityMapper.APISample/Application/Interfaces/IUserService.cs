using EntityMapper.APISample.Application.DTOs;
using EntityMapper.APISample.Domain.Entities;

namespace EntityMapper.APISample.Application.Interfaces
{
    public interface IUserService
    {
        Task<List<UserLoginDTO>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<List<User>> GetAllWithoutMapAsync(CancellationToken cancellationToken = default);
        Task<UserLoginDTO?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    }
}
