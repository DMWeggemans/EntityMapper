using EntityMapper.Models.Expressions;
using System.Linq.Expressions;
using System.Reflection;

namespace EntityMapper.Core.Rewriting
{
    internal static class QueryProjectionRewriter
    {
        private static readonly HashSet<string> TerminalScalarOperators = new HashSet<string>(StringComparer.Ordinal)
        {
            nameof(Queryable.SingleOrDefault),
            nameof(Queryable.FirstOrDefault),
            nameof(Queryable.Single),
            nameof(Queryable.First),
            nameof(Queryable.Last),
            nameof(Queryable.LastOrDefault)
        };

        private static readonly MethodInfo QueryableSelectMethod = typeof(Queryable)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(method => method.Name == nameof(Queryable.Select) && method.GetParameters().Length == 2 && method.GetParameters()[1].ParameterType.GetGenericArguments()[0].GetGenericArguments().Length == 2);

        private static readonly MethodInfo QueryableWhereMethod = typeof(Queryable)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(method => method.Name == nameof(Queryable.Where) && method.GetParameters().Length == 2 && method.GetParameters()[1].ParameterType.GetGenericArguments()[0].GetGenericArguments().Length == 2);

        public static bool TryRewriteQueryable(Expression queryExpression, Type sourceType, LambdaExpression projection, out Expression rewrittenQuery, int maxExpansionIterations = 32)
        {
            rewrittenQuery = queryExpression;
            ArgumentOutOfRangeException.ThrowIfLessThan(maxExpansionIterations, 1);

            Type expectedQueryableType = typeof(IQueryable<>).MakeGenericType(sourceType);
            if (!expectedQueryableType.IsAssignableFrom(queryExpression.Type))
                return false;

            LambdaExpression expandedProjection = ExpandProjection(projection, maxExpansionIterations);
            Type resultType = expandedProjection.ReturnType;
            MethodInfo selectMethod = QueryableSelectMethod.MakeGenericMethod(sourceType, resultType);
            rewrittenQuery = Expression.Call(null, selectMethod, queryExpression, Expression.Quote(expandedProjection));
            return true;
        }

        public static bool TryRewriteScalar(Expression queryExpression, Type sourceType, LambdaExpression projection, out Expression rewrittenQuery, int maxExpansionIterations = 32)
        {
            rewrittenQuery = queryExpression;
            ArgumentOutOfRangeException.ThrowIfLessThan(maxExpansionIterations, 1);
            if (queryExpression is not MethodCallExpression callExpression || callExpression.Method.DeclaringType != typeof(Queryable) || !callExpression.Method.IsGenericMethod || !TerminalScalarOperators.Contains(callExpression.Method.Name))
                return false;

            Type[] genericArguments = callExpression.Method.GetGenericArguments();
            if (genericArguments.Length != 1 || genericArguments[0] != sourceType)
                return false;

            LambdaExpression expandedProjection = ExpandProjection(projection, maxExpansionIterations);
            Type resultType = expandedProjection.ReturnType;
            Expression sourceExpression = callExpression.Arguments[0];

            if (callExpression.Arguments.Count == 2)
            {
                MethodInfo whereMethod = QueryableWhereMethod.MakeGenericMethod(sourceType);
                sourceExpression = Expression.Call(null, whereMethod, sourceExpression, callExpression.Arguments[1]);
            }
            else if (callExpression.Arguments.Count != 1)
            {
                return false;
            }

            MethodInfo selectMethod = QueryableSelectMethod.MakeGenericMethod(sourceType, resultType);
            Expression projectedSource = Expression.Call(null, selectMethod, sourceExpression, Expression.Quote(expandedProjection));

            MethodInfo terminalMethod = typeof(Queryable)
                .GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Single(method => method.Name == callExpression.Method.Name && method.IsGenericMethodDefinition && method.GetGenericArguments().Length == 1 && method.GetParameters().Length == 1)
                .MakeGenericMethod(resultType);

            rewrittenQuery = Expression.Call(null, terminalMethod, projectedSource);
            return true;
        }

        private static LambdaExpression ExpandProjection(LambdaExpression projection, int maxExpansionIterations)
        {
            if (projection.Parameters.Count != 1)
                return ExpressionExpander.ExpandWithoutType(projection, maxExpansionIterations: maxExpansionIterations);

            Type sourceType = projection.Parameters[0].Type;
            Type resultType = projection.ReturnType;
            Type delegateType = typeof(Func<,>).MakeGenericType(sourceType, resultType);
            Type lambdaType = typeof(Expression<>).MakeGenericType(delegateType);

            if (!lambdaType.IsInstanceOfType(projection))
                return ExpressionExpander.ExpandWithoutType(projection, maxExpansionIterations: maxExpansionIterations);

            return ExpressionExpander.ExpandWithoutType(projection, maxExpansionIterations: maxExpansionIterations);
        }
    }
}
