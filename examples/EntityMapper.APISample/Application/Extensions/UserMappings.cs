using EntityMapper.Extensions;
using EntityMapper.Models;
using EntityMapper.APISample.Application.DTOs;
using EntityMapper.APISample.Domain.Entities;

namespace EntityMapper.APISample.Application.Extensions;

public static class UserMappings
{
    public static MapperExpression<RefreshToken, TokenExpiryDto> ToTokenExpiryDTO(this RefreshToken token)
        => Mapper.Create(token, refreshToken => new TokenExpiryDto(refreshToken.ExpiresOn));

    public static MapperExpression<User, UserLoginDto> ToUserLoginDTO(this User user)
        => Mapper.Create(user, mappedUser => new UserLoginDto(
            mappedUser.Id,
            mappedUser.UserName,
            mappedUser.Email, new List<TokenExpiryDto>()
                /*mappedUser.RefreshTokens
                    .Select(refreshToken => refreshToken.ToTokenExpiryDTO().InMemory())
                    .ToList()*/));
}
