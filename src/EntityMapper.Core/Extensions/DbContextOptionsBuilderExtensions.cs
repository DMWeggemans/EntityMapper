using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore;
using EntityMapper.Core.Models;

namespace EntityMapper.Core.Extensions
{
    public static class DbContextOptionsBuilderExtensions
    {
        public static RepositoryOptions UseMapping(this DbContextOptionsBuilder optionsBuilder, Action<RepositoryOptions>? configure = null)
        {
            ArgumentNullException.ThrowIfNull(optionsBuilder);

            RepositoryOptions options = UseMapping(optionsBuilder).RepositoryOptions;
            configure?.Invoke(options);

            return options;
        }

        public static EntityMapperOptionsExtension UseMapping(this DbContextOptionsBuilder optionsBuilder)
        {
            ArgumentNullException.ThrowIfNull(optionsBuilder);

            IDbContextOptionsBuilderInfrastructure infrastructure = optionsBuilder;
            EntityMapperOptionsExtension extension = optionsBuilder.Options.FindExtension<EntityMapperOptionsExtension>()
                ?? new EntityMapperOptionsExtension();

            infrastructure.AddOrUpdateExtension(extension);
            return extension;
        }
    }
}
