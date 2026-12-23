using System.Linq.Expressions;

namespace EntityMapper.Models
{
    /// <summary>
    /// Wraps a projection expression from <typeparamref name="TSource"/> to <typeparamref name="TResult"/>
    /// for both in-memory execution and SQL expression expansion.
    /// </summary>
    /// <typeparam name="TSource">The source entity or model type.</typeparam>
    /// <typeparam name="TResult">The projected DTO or result type.</typeparam>
    public sealed class MapperExpression<TSource, TResult> : IMapperExpression
    {
        private readonly Lazy<Func<TSource, TResult>> _compiled;

        /// <summary>
        /// Gets the strongly typed projection expression tree.
        /// </summary>
        public Expression<Func<TSource, TResult>> Expression { get; }

        /// <summary>
        /// Gets a value indicating whether a source entity instance was bound when creating this mapper.
        /// </summary>
        public bool HasBoundSource { get; }

        /// <summary>
        /// Gets the bound source entity instance, if one was supplied; otherwise <see langword="default"/>.
        /// </summary>
        public TSource? Source { get; }

        LambdaExpression IMapperExpression.RawExpression => Expression;

        internal MapperExpression(Expression<Func<TSource, TResult>> expression)
        {
            Expression = expression ?? throw new ArgumentNullException(nameof(expression));
            HasBoundSource = false;
            Source = default;
            _compiled = new Lazy<Func<TSource, TResult>>(Expression.Compile);
        }

        internal MapperExpression(TSource source, Expression<Func<TSource, TResult>> expression)
        {
            Expression = expression ?? throw new ArgumentNullException(nameof(expression));
            HasBoundSource = true;
            Source = source;
            _compiled = new Lazy<Func<TSource, TResult>>(Expression.Compile);
        }

        /// <summary>
        /// Executes the projection in memory using the bound <see cref="Source"/> instance.
        /// </summary>
        /// <returns>The projected <typeparamref name="TResult"/> value.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when <see cref="HasBoundSource"/> is <see langword="false"/>. Call <see cref="InMemory(TSource)"/> instead.
        /// </exception>
        public TResult InMemory()
        {
            if (!HasBoundSource)
                throw new InvalidOperationException(
                    "This MapperExpression is unbound. Call InMemory(source) or create it with Mapper.Create(source, expression).");

            return _compiled.Value(Source!);
        }

        /// <summary>
        /// Executes the projection in memory against the supplied <paramref name="source"/> entity.
        /// </summary>
        /// <param name="source">The source entity instance to project.</param>
        /// <returns>The projected <typeparamref name="TResult"/> value.</returns>
        public TResult InMemory(TSource source)
            => _compiled.Value(source);
    }
}
