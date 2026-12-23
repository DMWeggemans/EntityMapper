using EntityMapper.Core.Extensions;
using EntityMapper.Core.Functions;
using EntityMapper.Extensions;
using EntityMapper.Tests.Data;
using EntityMapper.Tests.Mappers;
using EntityMapper.Tests.Models;
using EntityMapper.Tests.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace EntityMapper.Tests;

public sealed class EfCoreSqliteIntegrationTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly TestDbContext _context;

    public EfCoreSqliteIntegrationTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        DbContextOptionsBuilder<TestDbContext> optionsBuilder =
                new DbContextOptionsBuilder<TestDbContext>()
                    .UseSqlite(_connection);

        optionsBuilder.UseMapping();

        DbContextOptions<TestDbContext> options = optionsBuilder.Options;

        _context = new TestDbContext(options);
        _context.Database.EnsureCreated();

        _context.Users.AddRange(
            new User
            {
                Id = 1,
                Email = "ada@example.com",
                UserName = "ada",
                RefreshTokens =
                [
                    new RefreshToken { Id = 10, ExpiresOn = new DateTime(2027, 6, 15) },
                    new RefreshToken { Id = 11, ExpiresOn = new DateTime(2028, 6, 15) }
                ]
            },
            new User
            {
                Id = 2,
                Email = "grace@example.com",
                UserName = "grace",
                RefreshTokens =
                [
                    new RefreshToken { Id = 20, ExpiresOn = new DateTime(2029, 1, 1) }
                ]
            });
        _context.SaveChanges();
    }

    [Fact]
    public async Task StaticReadonlyTemplate_TranslatesNestedSelectToSqlite()
    {
        var projection = ExpressionExpander.Expand<User, UserLoginDto>(
            u => UserMappers.UserLoginTemplate.InMemory(u));

        UserLoginDto? result = await _context.Users
            .Where(u => u.Email == "ada@example.com")
            .Select(projection)
            .SingleOrDefaultAsync(TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Equal("ada", result.UserName);
        Assert.Equal(2, result.RefreshTokens.Count);
        Assert.Contains(result.RefreshTokens, t => t.ExpiresOn == new DateTime(2027, 6, 15));
    }

    [Fact]
    public async Task GeneratedMapExtension_GetByEmailAsync_ReturnsMappedDtoWithoutQueryOrRepositoryHop()
    {
        IUserRepository repository = new UserRepository(_context);

        UserLoginDto? ada = await repository
            .Map(u => u.ToUserLoginDto())
            .GetByEmailAsync("ada@example.com", TestContext.Current.CancellationToken);

        Assert.NotNull(ada);
        Assert.Equal(1, ada.Id);
        Assert.Equal("ada@example.com", ada.Email);
        Assert.Equal(2, ada.RefreshTokens.Count);

        // Second call with a different parameter verifies EF Core query caching does not bypass mapping.
        UserLoginDto? grace = await repository
            .Map(u => u.ToUserLoginDto())
            .GetByEmailAsync("grace@example.com", TestContext.Current.CancellationToken);

        Assert.NotNull(grace);
        Assert.Equal(2, grace.Id);
        Assert.Equal("grace@example.com", grace.Email);
        Assert.Single(grace.RefreshTokens);
    }

    [Fact]
    public async Task GeneratedMapExtension_GetAllAsync_ReturnsMappedList()
    {
        IUserRepository repository = new UserRepository(_context);

        List<UserLoginDto> all = await repository
            .Map(u => u.ToUserLoginDto())
            .GetAllAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, all.Count);
        Assert.Contains(all, u => u.UserName == "ada" && u.RefreshTokens.Count == 2);
        Assert.Contains(all, u => u.UserName == "grace" && u.RefreshTokens.Count == 1);
    }

    [Fact]
    public async Task GeneratedMapExtension_InlineProjection_WorksWithFirstOrDefaultMethod()
    {
        IUserRepository repository = new UserRepository(_context);

        var result = await repository
            .Map(u => new { u.Id, u.Email })
            .FirstOrDefaultByUserNameAsync("ada", TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Equal(1, result.Id);
        Assert.Equal("ada@example.com", result.Email);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}
