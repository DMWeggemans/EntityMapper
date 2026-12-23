using EntityMapper.APISample.Infrastructure.Repositories;
using EntityMapper.APISample.Infrastructure.Persistence;
using EntityMapper.APISample.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using EntityMapper.Core.Extensions;
using Microsoft.Data.Sqlite;

namespace EntityMapper.APISample.Infrastructure
{
    public static class Dependencies
    {
        public static IServiceCollection RegisterInfrastructure(this IServiceCollection services, string connectionString)
        {
            services.RegisterPersistence(connectionString);
            services.RegisterRepositories();

            return services;
        }

        private static IServiceCollection RegisterPersistence(this IServiceCollection services, string connectionString)
        {
            // Keep the connection alive for in memory sqlite database
            services.AddSingleton(_ =>
            {
                SqliteConnection connection = new SqliteConnection(connectionString);
                connection.Open();
                return connection;
            });

            services.AddDbContext<ApplicationDBContext>(options =>
            {
                options.UseSqlite(connectionString);
                options.UseMapping();
            });

            return services;
        }

        private static IServiceCollection RegisterRepositories(this IServiceCollection services)
        {
            services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
            services.AddScoped<IUserRepository, UserRepository>();

            return services;
        }
    }
}
