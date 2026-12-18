using System.Linq.Expressions;

namespace EntityMapper.Core.Models
{
    public sealed class ExpandingVisitor(IReadOnlyDictionary<string, object?>? outsideParameters, IReadOnlyDictionary<string, LambdaExpression>? nestedMappers) : ExpressionVisitor
    {
        private readonly IReadOnlyDictionary<string, object?>? _outsideParameters = outsideParameters;
        private readonly IReadOnlyDictionary<string, LambdaExpression>? _nestedMappers = nestedMappers;

        protected override Expression VisitParameter(ParameterExpression node)
        {
            if (_outsideParameters is not null && node.Name is not null && _outsideParameters.TryGetValue(node.Name, out object? value))
                return Expression.Constant(value, node.Type);

            return base.VisitParameter(node);
        }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (_nestedMappers is null || !_nestedMappers.TryGetValue(node.Method.Name, out LambdaExpression? nested) || node.Arguments.Count < 1)
                return base.VisitMethodCall(node);

            Expression? targetArgument = Visit(node.Arguments[0]);
            ParameterReplacer replacer = new ParameterReplacer(nested.Parameters[0], targetArgument);
            Expression? inlined = replacer.Visit(nested.Body);

            return Visit(inlined);
        }
    }
}
