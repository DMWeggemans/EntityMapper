using EntityMapper.Models.Models;
using System.Linq.Expressions;

namespace EntityMapper.Extensions
{
    /// <summary>
    /// Creates <see cref="MapperExpression{TSource, TResult}"/> instances for in-memory execution and SQL expression expansion.
    /// </summary>
    public static class Mapper
    {
        /// <summary>
        /// Creates an unbound mapper template from a projection expression tree.
        /// </summary>
        public static MapperExpression<TSource, TResult> Create<TSource, TResult>(Expression<Func<TSource, TResult>> expression)
        {
            ArgumentNullException.ThrowIfNull(expression);
            return new MapperExpression<TSource, TResult>(expression);
        }

        /// <summary>
        /// Creates a mapper bound to a specific <paramref name="source"/> instance for parameterless in-memory calls.
        /// </summary>
        public static MapperExpression<TSource, TResult> Create<TSource, TResult>(TSource source, Expression<Func<TSource, TResult>> expression)
        {
            ArgumentNullException.ThrowIfNull(expression);
            return new MapperExpression<TSource, TResult>(source, expression);
        }
    }
}
