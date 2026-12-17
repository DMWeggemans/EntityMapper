using Microsoft.EntityFrameworkCore;
using EntityMapper.Core.Models;

namespace EntityMapper.Core.Extensions
{
    public static class DbContextRepositoryOptionsExtensions
    {
        public static DbContextOptionsBuilder UseGenericRepository(this DbContextOptionsBuilder builder, Action<RepositoryOptions>? configure = null)
        {
            RepositoryOptions options = new RepositoryOptions();

            configure?.Invoke(options);

            return builder;
        }
    }
}
