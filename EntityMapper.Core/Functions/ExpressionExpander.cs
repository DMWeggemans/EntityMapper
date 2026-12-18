using EntityMapper.Core.Models;
using System.Linq.Expressions;

namespace EntityMapper.Core.Functions
{
    public static class ExpressionExpander
    {
        public static Expression<Func<TSource, TResult>> Expand<TSource, TResult>(Expression<Func<TSource, TResult>> root, IReadOnlyDictionary<string, object?>? outsideParameters = null, IReadOnlyDictionary<string, LambdaExpression>? nestedMappers = null)
        {
            ExpandingVisitor visitor = new ExpandingVisitor(outsideParameters, nestedMappers);
            Expression? body = visitor.Visit(root.Body);
            return Expression.Lambda<Func<TSource, TResult>>(body, root.Parameters);
        }

        public static LambdaExpression ExpandWithoutType(LambdaExpression root, IReadOnlyDictionary<string, object?>? outsideParameters = null, IReadOnlyDictionary<string, LambdaExpression>? nestedMappers = null)
        {
            ExpandingVisitor visitor = new ExpandingVisitor(outsideParameters, nestedMappers);
            Expression? body = visitor.Visit(root.Body);
            return Expression.Lambda(body, root.Parameters);
        }
    }
}
