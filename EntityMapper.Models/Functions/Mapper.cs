using System.Linq.Expressions;

namespace EntityMapper.Models
{
    public static class Mapper
    {
        public static MapperExpression<TSource, TResult> Create<TSource, TResult>(Expression<Func<TSource, TResult>> expression)
        {
            ArgumentNullException.ThrowIfNull(expression);
            return new MapperExpression<TSource, TResult>(expression);
        }

        public static MapperExpression<TSource, TResult> Create<TSource, TResult>(TSource source, Expression<Func<TSource, TResult>> expression)
        {
            ArgumentNullException.ThrowIfNull(expression);
            return new MapperExpression<TSource, TResult>(source, expression);
        }
    }
}
