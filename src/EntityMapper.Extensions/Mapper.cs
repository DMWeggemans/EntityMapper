using System.Linq.Expressions;
using EntityMapper.Models;

namespace EntityMapper.Extensions
{
    /// <summary>
    /// Factory methods for creating <see cref="MapperExpression{TSource, TResult}"/> instances.
    /// </summary>
    public static class Mapper
    {
        /// <summary>
        /// Creates an unbound mapper template from a projection expression.
        /// Intended for <c>static readonly</c> definitions and SQL queries using <c>.InMemory(entity)</c>.
        /// </summary>
        /// <typeparam name="TSource">The source entity type.</typeparam>
        /// <typeparam name="TResult">The projected result type.</typeparam>
        /// <param name="expression">An inline lambda expression defining the projection.</param>
        /// <returns>An unbound <see cref="MapperExpression{TSource, TResult}"/>.</returns>
        public static MapperExpression<TSource, TResult> Create<TSource, TResult>(Expression<Func<TSource, TResult>> expression)
        {
            ArgumentNullException.ThrowIfNull(expression);
            return new MapperExpression<TSource, TResult>(expression);
        }

        /// <summary>
        /// Creates a mapper bound to a specific <paramref name="source"/> instance.
        /// During SQL expansion, the bound instance is ignored in favor of the query root parameter.
        /// </summary>
        /// <typeparam name="TSource">The source entity type.</typeparam>
        /// <typeparam name="TResult">The projected result type.</typeparam>
        /// <param name="source">The source entity instance for in-memory evaluation.</param>
        /// <param name="expression">An inline lambda expression defining the projection.</param>
        /// <returns>A bound <see cref="MapperExpression{TSource, TResult}"/>.</returns>
        public static MapperExpression<TSource, TResult> Create<TSource, TResult>(TSource source, Expression<Func<TSource, TResult>> expression)
        {
            ArgumentNullException.ThrowIfNull(expression);
            return new MapperExpression<TSource, TResult>(source, expression);
        }
    }
}
