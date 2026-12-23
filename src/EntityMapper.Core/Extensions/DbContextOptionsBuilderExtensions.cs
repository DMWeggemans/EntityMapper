using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore;
using EntityMapper.Core.Functions;
using EntityMapper.Core.Models;

namespace EntityMapper.Core.Extensions
{
    /// <summary>
    /// Extension methods for enabling EntityMapper query interception on EF Core contexts.
    /// </summary>
    public static class DbContextOptionsBuilderExtensions
    {
        /// <summary>
        /// Enables EntityMapper SQL projection rewriting on the <see cref="DbContext"/> and optionally
        /// configures <see cref="RepositoryOptions"/>.
        /// </summary>
        /// <param name="optionsBuilder">The EF Core options builder.</param>
        /// <param name="configure">Optional callback to customize repository naming templates and expansion limits.</param>
        /// <returns>The configured <see cref="RepositoryOptions"/> instance.</returns>
        public static RepositoryOptions UseMapping(this DbContextOptionsBuilder optionsBuilder, Action<RepositoryOptions>? configure = null)
        {
            ArgumentNullException.ThrowIfNull(optionsBuilder);

            RepositoryOptions options = UseMapping(optionsBuilder).RepositoryOptions;
            configure?.Invoke(options);
            ExpressionExpander.ConfiguredMaxExpansionIterations = options.MaxExpansionIterations;

            return options;
        }

        /// <summary>
        /// Registers or updates the <see cref="EntityMapperOptionsExtension"/> on the <see cref="DbContext"/>.
        /// </summary>
        /// <param name="optionsBuilder">The EF Core options builder.</param>
        /// <returns>The active <see cref="EntityMapperOptionsExtension"/>.</returns>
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