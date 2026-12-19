using System.Linq.Expressions;
using EntityMapper.Core.Functions;
using EntityMapper.Models;
using EntityMapper.Tests.Mappers;
using EntityMapper.Tests.Models;
using Xunit;

namespace EntityMapper.Tests;

public sealed class ExpressionExpanderTests
{
    [Fact]
    public void Expand_InlinesStaticReadonlyTemplateAndNestedSelect()
    {
        Expression<Func<User, UserLoginDto>> expanded = ExpressionExpander.Expand<User, UserLoginDto>(
            u => UserMappers.UserLoginTemplate.InMemory(u));

        string text = expanded.ToString();
        Assert.DoesNotContain("InMemory", text);
        Assert.DoesNotContain("UserLoginTemplate", text);
        Assert.DoesNotContain("TokenExpiryTemplate", text);
        Assert.Contains("new TokenExpiryDto()", text);
    }

    [Fact]
    public void UnwrapMapperExpression_StripsBoundSourceAndInlinesNestedCalls()
    {
        Expression<Func<User, UserLoginDto>> expanded = ExpressionExpander.UnwrapMapperExpression<User, UserLoginDto>(
            u => u.ToUserLoginDto());

        string text = expanded.ToString();
        Assert.DoesNotContain("InMemory", text);
        Assert.DoesNotContain("ToUserLoginDto", text);
        Assert.DoesNotContain("ToTokenExpiryDto", text);
        Assert.Contains("new TokenExpiryDto()", text);
    }

    [Fact]
    public void Expand_DetectsCyclicMapperExpression()
    {
        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() =>
            ExpressionExpander.Expand<SelfNode, SelfNodeDto>(
                n => UserMappers.CyclicNodeTemplate.InMemory(n)));

        Assert.Contains("Cyclic MapperExpression detected", ex.Message);
    }

    [Fact]
    public void Expand_ThrowsWhenExpressionCompileNodeRemains()
    {
        Expression<Func<User, int>> inner = u => u.Id;
        Expression<Func<User, int>> selector = u => inner.Compile()(u);

        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() =>
            ExpressionExpander.Expand(selector));

        Assert.Contains("Compile()", ex.Message);
    }

    [Fact]
    public void Expand_ThrowsWhenUnboundTemplateCalledWithParameterlessInMemory()
    {
        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() =>
            ExpressionExpander.Expand<User, UserLoginDto>(
                u => UserMappers.UserLoginTemplate.InMemory()));

        Assert.Contains("parameterless .InMemory()", ex.Message);
    }
}
