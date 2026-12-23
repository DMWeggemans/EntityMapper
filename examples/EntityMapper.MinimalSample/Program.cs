using EntityMapper.Core.Extensions;
using EntityMapper.Extensions;
using EntityMapper.MinimalSample.Application.DTOs;
using EntityMapper.MinimalSample.Application.Extensions.Mappings;
using EntityMapper.MinimalSample.Domain.Entities;
using EntityMapper.MinimalSample.Domain.Interfaces;
using EntityMapper.MinimalSample.Infrastructure.Persistence;
using EntityMapper.MinimalSample.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EntityMapper.MinimalSample
{
    public static class Program
    {
        public static async Task Main(string[] args)
        {
            using SqliteConnection connection = new("Data Source=:memory:");
            connection.Open();

            DbContextOptionsBuilder<ApplicationDBContext> optionsBuilder =
                new DbContextOptionsBuilder<ApplicationDBContext>()
                    .UseSqlite(connection);

            optionsBuilder.UseMapping();

            DbContextOptions<ApplicationDBContext> options = optionsBuilder.Options;

            using ApplicationDBContext context = new ApplicationDBContext(options);
            context.Database.EnsureCreated();

            User seededUser = new User()
            {
                UserName = "ada",
                Email = "ada@example.com",
                RefreshTokens =
                [
                    new RefreshToken
                    {
                        ExpiresOn = new DateTime(2027, 12, 31, 0, 0, 0, DateTimeKind.Utc)
                    }
                ]
            };
            context.Users.Add(seededUser);
            context.SaveChanges();

            IUserRepository userRepository = new UserRepository(context);

            UserLoginDTO inMemoryDto = seededUser.ToUserLoginDTO().InMemory();
            Console.WriteLine($"InMemory: {inMemoryDto.UserName} ({inMemoryDto.RefreshTokens.Count} token)");

            UserLoginDTO? sqlDto = await userRepository
                .Map(u => u.ToUserLoginDTO())
                .GetByEmailAsync("ada@example.com");
            Console.WriteLine($"SQL GetByEmailAsync: {sqlDto?.UserName} ({sqlDto?.RefreshTokens.Count} token)");

            List<UserLoginDTO> allDtos = await userRepository
                .Map(u => u.ToUserLoginDTO())
                .GetAllAsync();
            Console.WriteLine($"SQL GetAllAsync: {allDtos.Count} user(s)");
        }
    }
}