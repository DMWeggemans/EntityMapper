using EntityMapper.APISample.Application.Extensions.Mappings;
using EntityMapper.APISample.Application.Interfaces;
using EntityMapper.APISample.Domain.Interfaces;
using EntityMapper.APISample.Application.DTOs;
using EntityMapper.APISample.Domain.Entities;
using EntityMapper.Extensions;

namespace EntityMapper.APISample.Application.Services
{
    public sealed class UserService(IUserRepository userRepository) : IUserService
    {
        public async Task<List<UserLoginDTO>> GetAllAsync(CancellationToken cancellationToken = default)
            => await userRepository
                .Map(user => user.ToUserLoginDTO())
                .GetAllAsync(cancellationToken);

        public async Task<List<User>> GetAllWithoutMapAsync(CancellationToken cancellationToken = default)
            => await userRepository.GetAllWithRefreshTokensAsync(cancellationToken);

        public async Task<UserLoginDTO?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
            => await userRepository
                .Map(user => user.ToUserLoginDTO())
                .GetByEmailAsync(email, cancellationToken);
    }
}
