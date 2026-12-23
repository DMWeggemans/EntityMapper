using EntityMapper.Core.Models;
using EntityMapper.Models;
using System.Linq.Expressions;

namespace EntityMapper.Core.Functions
{
    /// <summary>
    /// Expands <see cref="MapperExpression{TSource, TResult}"/> usages, <c>.InMemory()</c> markers,
    /// and registered nested mappers into EF Core-translatable expression trees.
    /// </summary>
    public static class ExpressionExpander
    {
        /// <summary>
        /// Maximum number of fixed-point expansion iterations before throwing.
        /// </summary>
        public const int MaxExpansionIterations = 32;

        internal static int ConfiguredMaxExpansionIterations { get; set; } = MaxExpansionIterations;

        /// <summary>
        /// Recursively expands a projection lambda to a fixed point and validates that no unexpanded
        /// mapper nodes or <c>.Compile()</c> calls remain.
        /// </summary>
        public static Expression<Func<TSource, TResult>> Expand<TSource, TResult>(
            Expression<Func<TSource, TResult>> root,
            IReadOnlyDictionary<string, object?>? outsideParameters = null,
            IReadOnlyDictionary<string, LambdaExpression>? nestedMappers = null,
            int? maxExpansionIterations = null)
        {
            ArgumentNullException.ThrowIfNull(root);

            int maxIterations = maxExpansionIterations ?? ConfiguredMaxExpansionIterations;
            Expression body = ExpandToFixedPoint(root.Body, outsideParameters, nestedMappers, maxIterations);
            ValidateExpandedTree(body);
            return Expression.Lambda<Func<TSource, TResult>>(body, root.Parameters);
        }

        /// <summary>
        /// Recursively expands an untyped <see cref="LambdaExpression"/> to a fixed point and validates it.
        /// </summary>
        public static LambdaExpression ExpandWithoutType(
            LambdaExpression root,
            IReadOnlyDictionary<string, object?>? outsideParameters = null,
            IReadOnlyDictionary<string, LambdaExpression>? nestedMappers = null,
            int? maxExpansionIterations = null)
        {
            ArgumentNullException.ThrowIfNull(root);

            int maxIterations = maxExpansionIterations ?? ConfiguredMaxExpansionIterations;
            Expression body = ExpandToFixedPoint(root.Body, outsideParameters, nestedMappers, maxIterations);
            ValidateExpandedTree(body);
            return Expression.Lambda(body, root.Parameters);
        }

        /// <summary>
        /// Unwraps a selector returning <see cref="MapperExpression{TSource, TResult}"/> into a direct
        /// projection lambda rebound to the outer query parameter.
        /// </summary>
        public static Expression<Func<TSource, TResult>> UnwrapMapperExpression<TSource, TResult>(
            Expression<Func<TSource, MapperExpression<TSource, TResult>>> selector,
            IReadOnlyDictionary<string, object?>? outsideParameters = null,
            IReadOnlyDictionary<string, LambdaExpression>? nestedMappers = null,
            int? maxExpansionIterations = null)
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

            Expression targetEntity = targetFromBody ?? selector.Parameters[0];
            Expression rebound = ParameterReplacer.Replace(lambda.Body, lambda.Parameters[0], targetEntity);

            int maxIterations = maxExpansionIterations ?? ConfiguredMaxExpansionIterations;
            Expression body = ExpandToFixedPoint(rebound, outsideParameters, nestedMappers, maxIterations);
            ValidateExpandedTree(body);
            return Expression.Lambda<Func<TSource, TResult>>(body, selector.Parameters);
        }

        /// <summary>
        /// Iteratively expands <paramref name="body"/> with <see cref="ExpandingVisitor"/> until no
        /// further changes occur or <paramref name="maxIterations"/> is reached.
        /// </summary>
        /// <param name="body">The expression body to expand.</param>
        /// <param name="outsideParameters">Optional map of external parameter names to constant values.</param>
        /// <param name="nestedMappers">Optional registry of nested mapper lambdas keyed by name.</param>
        /// <param name="maxIterations">Maximum number of expansion passes allowed before throwing.</param>
        /// <returns>The expanded expression tree at its fixed point.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when expansion does not converge within <paramref name="maxIterations"/> iterations.
        /// </exception>
        private static Expression ExpandToFixedPoint(
            Expression body,
            IReadOnlyDictionary<string, object?>? outsideParameters,
            IReadOnlyDictionary<string, LambdaExpression>? nestedMappers,
            int maxIterations)
        {
            ExpandingVisitor visitor = new ExpandingVisitor(outsideParameters, nestedMappers);
            Expression current = body;

            for (int iteration = 0; iteration < maxIterations; iteration++)
            {
                visitor.ResetChanged();
                Expression next = visitor.Visit(current);

                if (!visitor.Changed)
                    return next;

                current = next;
            }

            throw new InvalidOperationException(
                $"Expression expansion did not converge within {maxIterations} iterations. " +
                "Check for recursive or self-referencing MapperExpression definitions.");
        }

        private static void ValidateExpandedTree(Expression expression)
        {
            ExpandedTreeValidator validator = new ExpandedTreeValidator();
            validator.Visit(expression);
        }
    }
}