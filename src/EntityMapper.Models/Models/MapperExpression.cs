using EntityMapper.Models.Interfaces;
using System.Linq.Expressions;

namespace EntityMapper.Models.Models
{
    /// <summary>
    /// Wraps a projection expression from <typeparamref name="TSource"/> to <typeparamref name="TResult"/>
    /// for both in-memory execution and SQL expression expansion.
    /// </summary>
    public sealed class MapperExpression<TSource, TResult> : IMapperExpression
    {
        private readonly Lazy<Func<TSource, TResult>> CompiledDelegate;

        /// <summary>
        /// Gets the strongly typed projection expression tree.
        /// </summary>
        public Expression<Func<TSource, TResult>> Expression { get; }

        /// <summary>
        /// Gets whether a source entity was bound when creating this mapper.
        /// </summary>
        public bool HasBoundSource { get; }

        /// <summary>
        /// Gets the bound source entity if one was provided; otherwise <see langword="default"/>.
        /// </summary>
        public TSource? Source { get; }

        LambdaExpression IMapperExpression.RawExpression
            => Expression;

        public MapperExpression(Expression<Func<TSource, TResult>> expression)
        {
            Expression = expression
                ?? throw new ArgumentNullException(nameof(expression));

            HasBoundSource = false;
            Source = default;
            CompiledDelegate = new Lazy<Func<TSource, TResult>>(Expression.Compile);
        }

        public MapperExpression(TSource source, Expression<Func<TSource, TResult>> expression)
        {
            Expression = expression
                ?? throw new ArgumentNullException(nameof(expression));

            HasBoundSource = true;
            Source = source;
            CompiledDelegate = new Lazy<Func<TSource, TResult>>(Expression.Compile);
        }

        /// <summary>
        /// Runs the projection in memory using the bound <see cref="Source"/> object.
        /// </summary>
        public TResult InMemory()
        {
            if (!HasBoundSource)
                throw new InvalidOperationException("This MapperExpression is unbound. Call InMemory(source) or create it with Mapper.Create(source, expression).");

            return CompiledDelegate.Value(Source!);
        }

        /// <summary>
        /// Runs the projection in memory against the provided <paramref name="source"/> object.
        /// </summary>
        public TResult InMemory(TSource source)
            => CompiledDelegate.Value(source);
    }
}
