using EntityMapper.Core.Models;

namespace EntityMapper.Core.Extensions
{
    /// <summary>
    /// Fluent configuration extensions for <see cref="RepositoryOptions"/>.
    /// </summary>
    public static class DbContextRepositoryOptionsExtensions
    {
        /// <summary>
        /// Ensures mapping is enabled and applies an optional <paramref name="configure"/> callback.
        /// </summary>
        /// <param name="options">The repository options instance.</param>
        /// <param name="configure">Optional configuration delegate.</param>
        /// <returns>The same <see cref="RepositoryOptions"/> instance for chaining.</returns>
        public static RepositoryOptions UseMapping(this RepositoryOptions options, Action<RepositoryOptions>? configure = null)
        {
            ArgumentNullException.ThrowIfNull(options);

            options.UseMapping();
            configure?.Invoke(options);

            return options;
        }
    }
}
