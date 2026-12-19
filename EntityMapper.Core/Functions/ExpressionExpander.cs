using EntityMapper.Core.Models;
using EntityMapper.Models;
using System.Linq.Expressions;

namespace EntityMapper.Core.Functions
{
    public static class ExpressionExpander
    {
        public const int MaxExpansionIterations = 32;

        public static Expression<Func<TSource, TResult>> Expand<TSource, TResult>(
            Expression<Func<TSource, TResult>> root,
            IReadOnlyDictionary<string, object?>? outsideParameters = null,
            IReadOnlyDictionary<string, LambdaExpression>? nestedMappers = null)
        {
            ArgumentNullException.ThrowIfNull(root);

            Expression body = ExpandToFixedPoint(root.Body, outsideParameters, nestedMappers);
            ValidateExpandedTree(body);
            return Expression.Lambda<Func<TSource, TResult>>(body, root.Parameters);
        }

        public static LambdaExpression ExpandWithoutType(
            LambdaExpression root,
            IReadOnlyDictionary<string, object?>? outsideParameters = null,
            IReadOnlyDictionary<string, LambdaExpression>? nestedMappers = null)
        {
            ArgumentNullException.ThrowIfNull(root);

            Expression body = ExpandToFixedPoint(root.Body, outsideParameters, nestedMappers);
            ValidateExpandedTree(body);
            return Expression.Lambda(body, root.Parameters);
        }

        public static Expression<Func<TSource, TResult>> UnwrapMapperExpression<TSource, TResult>(
            Expression<Func<TSource, MapperExpression<TSource, TResult>>> selector,
            IReadOnlyDictionary<string, object?>? outsideParameters = null,
            IReadOnlyDictionary<string, LambdaExpression>? nestedMappers = null)
        {
            ArgumentNullException.ThrowIfNull(selector);

            if (selector.Parameters.Count != 1)
                throw new InvalidOperationException(
                    $"Selector must have exactly 1 parameter, but found {selector.Parameters.Count}.");

            ExpandingVisitor resolver = new ExpandingVisitor(outsideParameters, nestedMappers);
            (LambdaExpression lambda, Expression? targetFromBody, string key) = resolver.ResolveMapperExpression(selector.Body);

            if (lambda.Parameters.Count != 1)
                throw new InvalidOperationException(
                    $"MapperExpression '{key}' must have exactly 1 parameter, but found {lambda.Parameters.Count}.");

            // Prefer the outer selector's parameter so the resulting lambda stays bound to the query root.
            // Intentionally ignore any captured Source instance on bound MapperExpression instances.
            Expression targetEntity = targetFromBody ?? selector.Parameters[0];
            Expression rebound = ParameterReplacer.Replace(lambda.Body, lambda.Parameters[0], targetEntity);

            Expression body = ExpandToFixedPoint(rebound, outsideParameters, nestedMappers);
            ValidateExpandedTree(body);
            return Expression.Lambda<Func<TSource, TResult>>(body, selector.Parameters);
        }

        private static Expression ExpandToFixedPoint(
            Expression body,
            IReadOnlyDictionary<string, object?>? outsideParameters,
            IReadOnlyDictionary<string, LambdaExpression>? nestedMappers)
        {
            ExpandingVisitor visitor = new ExpandingVisitor(outsideParameters, nestedMappers);
            Expression current = body;

            for (int iteration = 0; iteration < MaxExpansionIterations; iteration++)
            {
                visitor.ResetChanged();
                Expression next = visitor.Visit(current);

                if (!visitor.Changed)
                    return next;

                current = next;
            }

            throw new InvalidOperationException(
                $"Expression expansion did not converge within {MaxExpansionIterations} iterations. " +
                "Check for recursive or self-referencing MapperExpression definitions.");
        }

        private static void ValidateExpandedTree(Expression expression)
        {
            ExpandedTreeValidator validator = new ExpandedTreeValidator();
            validator.Visit(expression);
        }
    }
}
