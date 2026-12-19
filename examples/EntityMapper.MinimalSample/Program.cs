using EntityMapper.Extensions;
using EntityMapper.Core.Extensions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Project.Application.Dtos;
using Project.Application.Extensions;
using Project.Domain.Entities;
using Project.Domain.Interfaces;
using Project.Infrastructure.Data;
using Project.Infrastructure.Repositories;

using SqliteConnection connection = new("Data Source=:memory:");
connection.Open();

DbContextOptions<SampleDbContext> options = new DbContextOptionsBuilder<SampleDbContext>()
    .UseSqlite(connection)
    .UseMapping()
    .Options;

using SampleDbContext context = new(options);
context.Database.EnsureCreated();

User seededUser = new()
{
    UserName = "ada",
    Email = "ada@example.com",
    RefreshTokens = [new RefreshToken { ExpiresOn = new DateTime(2027, 12, 31) }]
};
context.Users.Add(seededUser);
context.SaveChanges();

// In-memory mapping
UserLoginDto inMemoryDto = seededUser.ToUserLoginDto().InMemory();
Console.WriteLine($"InMemory: {inMemoryDto.UserName} ({inMemoryDto.RefreshTokens.Count} token)");

// SQL-translated mapping directly on custom repository methods (no .Query() or .Repository hop)
IUserRepository userRepository = new UserRepository(context);

UserLoginDto? sqlDto = await userRepository
    .Map(u => u.ToUserLoginDto())
    .GetByEmailAsync("ada@example.com");

Console.WriteLine($"SQL GetByEmailAsync: {sqlDto?.UserName} ({sqlDto?.RefreshTokens.Count} token)");

List<UserLoginDto> allDtos = await userRepository
    .Map(u => u.ToUserLoginDto())
    .GetAllAsync();

Console.WriteLine($"SQL GetAllAsync: {allDtos.Count} user(s)");
