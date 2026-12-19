using EntityMapper.APISample.Application.DTOs;

namespace EntityMapper.APISample.Application.Interfaces;

public interface IUserService
{
    Task<List<UserLoginDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<UserLoginDto?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
}
