using EntityMapper.Core.Models;
using System.Linq.Expressions;
using System.Reflection;

namespace EntityMapper.Core.Extensions
{
    public static class RepositoryMapExtensions
    {
        public static TRepository Map<TRepository, TEntity, TValue>(this TRepository repository, Expression<Func<TEntity, TValue>> selector) where TRepository : class
        {
            TRepository proxy = DispatchProxy.Create<TRepository, MappingProxy<TRepository>>();
            ((MappingProxy<TRepository>) (object) proxy).Initialize(repository, selector);
            return proxy;
        }
    }
}
