using EntityMapper.Extensions;
using EntityMapper.APISample.Application.DTOs;
using EntityMapper.APISample.Application.Extensions;
using EntityMapper.APISample.Application.Interfaces;
using EntityMapper.APISample.Domain.Interfaces;

namespace EntityMapper.APISample.Application.Services;

public sealed class UserService(IUserRepository userRepository) : IUserService
{
    public Task<List<UserLoginDto>> GetAllAsync(CancellationToken cancellationToken = default)
        => userRepository
            .Map(user => user.ToUserLoginDTO())
            .GetAllAsync(cancellationToken);

    public Task<UserLoginDto?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
        => userRepository
            .Map(user => user.ToUserLoginDTO())
            .GetByEmailAsync(email, cancellationToken);
}
