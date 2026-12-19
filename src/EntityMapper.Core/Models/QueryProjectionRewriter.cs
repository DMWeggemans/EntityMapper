using System.Linq.Expressions;
using System.Reflection;

namespace EntityMapper.Core.Models
{
    internal static class QueryProjectionRewriter
    {
        private static readonly HashSet<string> TerminalScalarOperators = new(StringComparer.Ordinal)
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
            .Single(m => m.Name == nameof(Queryable.Select)
                         && m.GetParameters().Length == 2
                         && m.GetParameters()[1].ParameterType.GetGenericArguments()[0].GetGenericArguments().Length == 2);

        private static readonly MethodInfo QueryableWhereMethod = typeof(Queryable)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(m => m.Name == nameof(Queryable.Where)
                         && m.GetParameters().Length == 2
                         && m.GetParameters()[1].ParameterType.GetGenericArguments()[0].GetGenericArguments().Length == 2);

        public static bool TryRewriteQueryable(
            Expression query,
            Type sourceType,
            LambdaExpression projection,
            out Expression rewrittenQuery)
        {
            rewrittenQuery = query;

            Type expectedQueryable = typeof(IQueryable<>).MakeGenericType(sourceType);
            if (!expectedQueryable.IsAssignableFrom(query.Type))
                return false;

            Type dtoType = projection.ReturnType;
            MethodInfo selectMethod = QueryableSelectMethod.MakeGenericMethod(sourceType, dtoType);
            rewrittenQuery = Expression.Call(null, selectMethod, query, Expression.Quote(projection));
            return true;
        }

        public static bool TryRewriteScalar(
            Expression query,
            Type sourceType,
            LambdaExpression projection,
            out Expression rewrittenQuery)
        {
            rewrittenQuery = query;

            if (query is not MethodCallExpression call
                || call.Method.DeclaringType != typeof(Queryable)
                || !call.Method.IsGenericMethod
                || !TerminalScalarOperators.Contains(call.Method.Name))
            {
                return false;
            }

            Type[] genericArgs = call.Method.GetGenericArguments();
            if (genericArgs.Length != 1 || genericArgs[0] != sourceType)
                return false;

            Type dtoType = projection.ReturnType;
            Expression source = call.Arguments[0];

            if (call.Arguments.Count == 2)
            {
                // Apply the predicate BEFORE projecting so SQL filters on entity columns.
                MethodInfo whereMethod = QueryableWhereMethod.MakeGenericMethod(sourceType);
                source = Expression.Call(null, whereMethod, source, call.Arguments[1]);
            }
            else if (call.Arguments.Count != 1)
            {
                return false;
            }

            MethodInfo selectMethod = QueryableSelectMethod.MakeGenericMethod(sourceType, dtoType);
            Expression projectedSource = Expression.Call(null, selectMethod, source, Expression.Quote(projection));

            MethodInfo terminalMethod = typeof(Queryable)
                .GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Single(m => m.Name == call.Method.Name
                             && m.IsGenericMethodDefinition
                             && m.GetGenericArguments().Length == 1
                             && m.GetParameters().Length == 1)
                .MakeGenericMethod(dtoType);
            rewrittenQuery = Expression.Call(null, terminalMethod, projectedSource);
            return true;
        }
    }
}
