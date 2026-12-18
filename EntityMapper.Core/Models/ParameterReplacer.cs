using System.Linq.Expressions;

namespace EntityMapper.Core.Models
{
    public sealed class ParameterReplacer(ParameterExpression target, Expression replacement) : ExpressionVisitor
    {
        private readonly ParameterExpression _target = target;
        private readonly Expression _replacement = replacement;

        protected override Expression VisitParameter(ParameterExpression node)
            => ReferenceEquals(node, _target) ? _replacement : base.VisitParameter(node);
    }
}
