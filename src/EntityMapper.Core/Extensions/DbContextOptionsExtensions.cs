using Microsoft.EntityFrameworkCore.Infrastructure;
using EntityMapper.Models.Expressions;
using Microsoft.EntityFrameworkCore;
using EntityMapper.Core.Options;

namespace EntityMapper.Core.Extensions
{
    /// <summary>
    /// EF Core configuration extensions for enabling EntityMapper query interception.
    /// </summary>
    public static class DbContextOptionsExtensions
    {
        /// <summary>
        /// Enables EntityMapper SQL projection rewriting on the <see cref="DbContextOptionsBuilder"/>.
        /// </summary>
        public static DbContextOptionsBuilder UseMapping(this DbContextOptionsBuilder optionsBuilder, Action<RepositoryOptions>? configure = null)
        {
            ArgumentNullException.ThrowIfNull(optionsBuilder);

            RepositoryOptions options = new RepositoryOptions();
            configure?.Invoke(options);
            ExpressionExpander.MaxExpansionIterations = options.MaxExpansionIterations;

            ((IDbContextOptionsBuilderInfrastructure)optionsBuilder).AddOrUpdateExtension(
                new EntityMapperOptionsExtension(options));

            return optionsBuilder;
        }

        /// <summary>
        /// Enables EntityMapper SQL projection rewriting on a typed <see cref="DbContextOptionsBuilder{TContext}"/>.
        /// </summary>
        public static DbContextOptionsBuilder<TContext> UseMapping<TContext>(this DbContextOptionsBuilder<TContext> optionsBuilder, Action<RepositoryOptions>? configure = null) where TContext : DbContext
        {
            ArgumentNullException.ThrowIfNull(optionsBuilder);
            UseMapping((DbContextOptionsBuilder)optionsBuilder, configure);
            return optionsBuilder;
        }
    }
}
