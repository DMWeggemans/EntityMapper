using EntityMapper.Core.Models;

namespace EntityMapper.Core.Extensions
{
    public static class DbContextRepositoryOptionsExtensions
    {
        public static RepositoryOptions UseMapping(this RepositoryOptions options, Action<RepositoryOptions>? configure = null)
        {
            ArgumentNullException.ThrowIfNull(options);

            options.UseMapping();
            configure?.Invoke(options);

            return options;
        }
    }
}
