using EntityMapper.APISample.Application.DTOs;
using EntityMapper.APISample.Domain.Entities;
using EntityMapper.Extensions;
using EntityMapper.Models;

namespace EntityMapper.APISample.Application.Extensions.Mappings;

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
