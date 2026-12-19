using EntityMapper.Extensions;
using EntityMapper.Models;
using EntityMapper.Tests.Mappers;
using EntityMapper.Tests.Models;
using Xunit;

namespace EntityMapper.Tests;

public sealed class MapperExpressionTests
{
    [Fact]
    public void UnboundTemplate_InMemoryWithSource_MapsCorrectly()
    {
        User user = new()
        {
            Id = 1,
            Email = "ada@example.com",
            UserName = "ada",
            RefreshTokens = [new RefreshToken { Id = 10, ExpiresOn = new DateTime(2027, 1, 1) }]
        };

        UserLoginDto dto = UserMappers.UserLoginTemplate.InMemory(user);

        Assert.Equal(1, dto.Id);
        Assert.Equal("ada@example.com", dto.Email);
        Assert.Single(dto.RefreshTokens);
        Assert.Equal(new DateTime(2027, 1, 1), dto.RefreshTokens[0].ExpiresOn);
    }

    [Fact]
    public void BoundExtension_InMemoryWithoutArgs_MapsCorrectly()
    {
        User user = new()
        {
            Id = 2,
            Email = "grace@example.com",
            UserName = "grace",
            RefreshTokens = [new RefreshToken { Id = 20, ExpiresOn = new DateTime(2028, 2, 2) }]
        };

        UserLoginDto dto = user.ToUserLoginDto().InMemory();

        Assert.Equal(2, dto.Id);
        Assert.Equal("grace@example.com", dto.Email);
        Assert.Single(dto.RefreshTokens);
        Assert.Equal(new DateTime(2028, 2, 2), dto.RefreshTokens[0].ExpiresOn);
    }

    [Fact]
    public void UnboundTemplate_ParameterlessInMemory_ThrowsInvalidOperationException()
    {
        Assert.Throws<InvalidOperationException>(() => UserMappers.UserLoginTemplate.InMemory());
    }

    [Fact]
    public void BoundNullSource_TracksHasBoundSourceTrue()
    {
        MapperExpression<User?, int> boundNull = Mapper.Create<User?, int>(null, u => u == null ? -1 : u.Id);

        Assert.True(boundNull.HasBoundSource);
        Assert.Equal(-1, boundNull.InMemory());
    }
}
