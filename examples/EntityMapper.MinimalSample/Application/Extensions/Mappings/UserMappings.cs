using EntityMapper.Extensions;
using EntityMapper.MinimalSample.Application.DTOs;
using EntityMapper.MinimalSample.Domain.Entities;
using EntityMapper.Models;

namespace EntityMapper.MinimalSample.Application.Extensions.Mappings;

public static class UserMappings
{
    public static MapperExpression<RefreshToken, TokenExpiryDTO> ToTokenExpiryDTO(this RefreshToken refreshToken)
        => Mapper.Create(refreshToken, rt => new TokenExpiryDTO(rt.ExpiresOn));

    public static MapperExpression<User, UserLoginDTO> ToUserLoginDTO(this User user)
        => Mapper.Create(user, u => new UserLoginDTO(
            u.Id,
            u.UserName,
            u.Email,
            u.RefreshTokens.Select(refreshToken => refreshToken.ToTokenExpiryDTO().InMemory())
                .ToList()));
}
