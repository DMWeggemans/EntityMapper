using EntityMapper.MinimalSample.Application.Extensions.Mappings;
using EntityMapper.MinimalSample.Infrastructure.Repositories;
using EntityMapper.MinimalSample.Infrastructure.Persistence;
using EntityMapper.MinimalSample.Domain.Interfaces;
using EntityMapper.MinimalSample.Application.DTOs;
using EntityMapper.MinimalSample.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using EntityMapper.Core.Extensions;
using EntityMapper.Extensions;
using Microsoft.Data.Sqlite;

namespace EntityMapper.MinimalSample
{
    public static class Program
    {
        public static async Task Main(string[] args)
        {
            using SqliteConnection connection = new SqliteConnection("Data Source=:memory:");
            connection.Open();

            DbContextOptions<ApplicationDBContext> options = new DbContextOptionsBuilder<ApplicationDBContext>()
                .UseSqlite(connection)
                .UseMapping()
                .Options;

            using ApplicationDBContext context = new ApplicationDBContext(options);
            context.Database.EnsureCreated();

            User seededUser = new User()
            {
                UserName = "ada",
                Email = "ada@example.com",
                RefreshTokens = [
                    new RefreshToken()
                    {
                        ExpiresOn = new DateTime(2027, 12, 31)
                    }]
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