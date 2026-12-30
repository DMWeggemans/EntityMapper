using EntityMapper.Models.Models;
using System.Linq.Expressions;

namespace EntityMapper.Models.Expressions
{
    /// <summary>
    /// Expands mapper expressions and <c>.InMemory(...)</c> markers into a single tree EF Core can translate to SQL.
    /// </summary>
    public static class ExpressionExpander
    {
        /// <summary>
        /// Process-wide maximum rewrite passes used when no override is passed.
        /// </summary>
        public static int MaxExpansionIterations { get; set; } = 32;

        /// <summary>
        /// Expands a typed projection lambda to a fixed point and validates the result.
        /// </summary>
        public static Expression<Func<TSource, TResult>> Expand<TSource, TResult>(Expression<Func<TSource, TResult>> rootExpression, IReadOnlyDictionary<string, object?>? outsideParameters = null, IReadOnlyDictionary<string, LambdaExpression>? nestedMappers = null, int? maxExpansionIterations = null)
        {
            ArgumentNullException.ThrowIfNull(rootExpression);

            int maxIterations = maxExpansionIterations ?? MaxExpansionIterations;
            Expression expandedBody = ExpandToFixedPoint(rootExpression.Body, outsideParameters, nestedMappers, maxIterations);
            ValidateExpandedTree(expandedBody);

            return Expression.Lambda<Func<TSource, TResult>>(expandedBody, rootExpression.Parameters);
        }

        /// <summary>
        /// Expands an untyped lambda to a fixed point and validates the result.
        /// </summary>
        public static LambdaExpression ExpandWithoutType(LambdaExpression rootExpression, IReadOnlyDictionary<string, object?>? outsideParameters = null, IReadOnlyDictionary<string, LambdaExpression>? nestedMappers = null, int? maxExpansionIterations = null)
        {
            ArgumentNullException.ThrowIfNull(rootExpression);

            int maxIterations = maxExpansionIterations ?? MaxExpansionIterations;
            Expression expandedBody = ExpandToFixedPoint(rootExpression.Body, outsideParameters, nestedMappers, maxIterations);
            ValidateExpandedTree(expandedBody);

            return Expression.Lambda(expandedBody, rootExpression.Parameters);
        }

        /// <summary>
        /// Unwraps a selector returning a <see cref="MapperExpression{TSource, TResult}"/> into a direct projection lambda.
        /// </summary>
        public static Expression<Func<TSource, TResult>> UnwrapMapperExpression<TSource, TResult>(Expression<Func<TSource, MapperExpression<TSource, TResult>>> selector, IReadOnlyDictionary<string, object?>? outsideParameters = null, IReadOnlyDictionary<string, LambdaExpression>? nestedMappers = null, int? maxExpansionIterations = null)
        {
            ArgumentNullException.ThrowIfNull(selector);
            if (selector.Parameters.Count != 1)
                throw new InvalidOperationException($"Selector must have exactly 1 parameter, but found {selector.Parameters.Count}.");

            ExpandingVisitor resolver = new(outsideParameters, nestedMappers);
            (LambdaExpression lambdaExpression, Expression? targetFromBody, string key) = resolver.ResolveMapperExpression(selector.Body);
            if (lambdaExpression.Parameters.Count != 1)
                throw new InvalidOperationException($"MapperExpression '{key}' must have exactly 1 parameter, but found {lambdaExpression.Parameters.Count}.");

            Expression targetEntity = targetFromBody ?? selector.Parameters[0];
            Expression reboundExpression = ParameterReplacer.Replace(lambdaExpression.Body, lambdaExpression.Parameters[0], targetEntity);

            int maxIterations = maxExpansionIterations ?? MaxExpansionIterations;
            Expression expandedBody = ExpandToFixedPoint(reboundExpression, outsideParameters, nestedMappers, maxIterations);
            ValidateExpandedTree(expandedBody);

            return Expression.Lambda<Func<TSource, TResult>>(expandedBody, selector.Parameters);
        }

        private static Expression ExpandToFixedPoint(Expression body, IReadOnlyDictionary<string, object?>? outsideParameters, IReadOnlyDictionary<string, LambdaExpression>? nestedMappers, int maxIterations)
        {
            if (maxIterations < 1)
                throw new ArgumentOutOfRangeException(nameof(maxIterations), "Max expansion iterations must be at least 1.");

            ExpandingVisitor visitor = new(outsideParameters, nestedMappers);
            Expression currentExpression = body;

            for (int iteration = 0; iteration < maxIterations; iteration++)
            {
                visitor.ResetChanged();

                Expression nextExpression = visitor.Visit(currentExpression);
                if (!visitor.Changed)
                    return nextExpression;

                currentExpression = nextExpression;
            }

            throw new InvalidOperationException($"Expression expansion did not converge within {maxIterations} iterations. Check for recursive or self-referencing MapperExpression definitions.");
        }

        private static void ValidateExpandedTree(Expression expression)
        {
            ExpandedTreeValidator validator = new ExpandedTreeValidator();
            validator.Visit(expression);
        }
    }
}
