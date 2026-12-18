using EntityMapper.Core.Interfaces;
using EntityMapper.Core.Models;
using System.Linq.Expressions;

namespace EntityMapper.Core.Extensions
{
    public static class RepositoryMapExtensions
    {
        public static MappingProxy<TRepository, TEntity, TResult> Map<TRepository, TEntity, TResult>(this TRepository repository, Expression<Func<TEntity, TResult>> selector, params object?[] outsideParameters) where TRepository : class
        {
            ArgumentNullException.ThrowIfNull(repository);
            ArgumentNullException.ThrowIfNull(selector);

            if (repository is IMappingProxy)
                throw new InvalidOperationException("Double .Map(...) calls on the same repository chain are not allowed. Use a single .Map(...) projection per query.");

            ScopeData scope = new ScopeData(typeof(TEntity), typeof(TResult), selector, outsideParameters);
            return new MappingProxy<TRepository, TEntity, TResult>(repository, scope);
        }
    }
}
