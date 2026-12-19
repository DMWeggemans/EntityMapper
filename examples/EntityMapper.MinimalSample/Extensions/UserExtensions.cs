using EntityMapper.Extensions;
using EntityMapper.Models;
using Project.Application.Dtos;
using Project.Domain.Entities;

namespace Project.Application.Extensions;

public static class UserExtensions
{
    public static readonly MapperExpression<RefreshToken, TokenExpiryDto> TokenExpiryTemplate =
        Mapper.Create<RefreshToken, TokenExpiryDto>(rt => new TokenExpiryDto
        {
            ExpiresOn = rt.ExpiresOn
        });

    public static MapperExpression<RefreshToken, TokenExpiryDto> ToTokenExpiryDto(this RefreshToken token)
        => Mapper.Create(token, rt => new TokenExpiryDto
        {
            ExpiresOn = rt.ExpiresOn
        });

    public static MapperExpression<User, UserLoginDto> ToUserLoginDto(this User user)
        => Mapper.Create(user, u => new UserLoginDto
        {
            Id = u.Id,
            UserName = u.UserName,
            Email = u.Email,
            RefreshTokens = u.RefreshTokens.Select(rt => rt.ToTokenExpiryDto().InMemory()).ToList()
        });
}
