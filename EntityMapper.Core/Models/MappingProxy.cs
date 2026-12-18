using EntityMapper.Core.Interfaces;
using EntityMapper.Core.Functions;
using System.Reflection;
using System.Linq.Expressions;

namespace EntityMapper.Core.Models
{
    public sealed class MappingProxy<TRepository, TEntity, TResult>(TRepository repository, ScopeData scope) : IMappingProxy where TRepository : class
    {
        public TRepository Repository { get; } = repository;
        public ScopeData Scope { get; } = scope;

        public MappingProxy<TRepository, TEntity, TNext> Map<TNext>(Expression<Func<TEntity, TNext>> selector)
            => throw new InvalidOperationException("Double .Map(...) calls on the same repository chain are not allowed. Use a single .Map(...) projection per query.");
    }
}
