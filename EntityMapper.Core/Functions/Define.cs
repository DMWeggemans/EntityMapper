using System.Linq.Expressions;

namespace EntityMapper.Core.Functions
{
    public static class Mapper
    {
        public static Expression<Func<TSource, TResult>> Define<TSource, TResult>(Expression<Func<TSource, TResult>> expression)
            => expression ?? throw new ArgumentNullException(nameof(expression));
    }
}
