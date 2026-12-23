using EntityMapper.MinimalSample.Application.Extensions.Mappings;
using EntityMapper.MinimalSample.Application.Interfaces;
using EntityMapper.MinimalSample.Domain.Interfaces;
using EntityMapper.MinimalSample.Application.DTOs;
using EntityMapper.Extensions;

namespace EntityMapper.MinimalSample.Application.Services
{
    public sealed class UserService(IUserRepository userRepository) : IUserService
    {
        public async Task<List<UserLoginDTO>> GetAllAsync(CancellationToken cancellationToken = default)
            => await userRepository
                .Map(user => user.ToUserLoginDTO())
                .GetAllAsync(cancellationToken);

        public async Task<UserLoginDTO?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
            => await userRepository
                .Map(user => user.ToUserLoginDTO())
                .GetByEmailAsync(email, cancellationToken);
    }
}
