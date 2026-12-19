using EntityMapper.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace EntityMapper.Core.Extensions
{
    public static class DbContextOptionsBuilderExtensions
    {
        public static DbContextOptionsBuilder UseMapping(this DbContextOptionsBuilder optionsBuilder)
        {
            ArgumentNullException.ThrowIfNull(optionsBuilder);

            IDbContextOptionsBuilderInfrastructure infrastructure = optionsBuilder;
            EntityMapperOptionsExtension extension = optionsBuilder.Options.FindExtension<EntityMapperOptionsExtension>()
                ?? new EntityMapperOptionsExtension();

            infrastructure.AddOrUpdateExtension(extension);
            return optionsBuilder;
        }

        public static DbContextOptionsBuilder<TContext> UseMapping<TContext>(this DbContextOptionsBuilder<TContext> optionsBuilder)
            where TContext : DbContext
        {
            ArgumentNullException.ThrowIfNull(optionsBuilder);

            UseMapping((DbContextOptionsBuilder)optionsBuilder);
            return optionsBuilder;
        }
    }
}
