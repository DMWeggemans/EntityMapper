using EntityMapper.Extensions;
using EntityMapper.Models;
using EntityMapper.Tests.Models;

namespace EntityMapper.Tests.Mappers;

public static class UserMappers
{
    public static readonly MapperExpression<RefreshToken, TokenExpiryDto> TokenExpiryTemplate =
        Mapper.Create<RefreshToken, TokenExpiryDto>(rt => new TokenExpiryDto
        {
            ExpiresOn = rt.ExpiresOn
        });

    public static readonly MapperExpression<User, UserLoginDto> UserLoginTemplate =
        Mapper.Create<User, UserLoginDto>(user => new UserLoginDto
        {
            Id = user.Id,
            Email = user.Email,
            UserName = user.UserName,
            RefreshTokens = user.RefreshTokens.Select(rt => TokenExpiryTemplate.InMemory(rt)).ToList()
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
            Email = u.Email,
            UserName = u.UserName,
            RefreshTokens = u.RefreshTokens.Select(rt => rt.ToTokenExpiryDto().InMemory()).ToList()
        });

    public static readonly MapperExpression<SelfNode, SelfNodeDto> CyclicNodeTemplate =
        Mapper.Create<SelfNode, SelfNodeDto>(node => new SelfNodeDto
        {
            Id = node.Id,
            Child = node.Child != null ? CyclicNodeTemplate!.InMemory(node.Child) : null
        });
}
