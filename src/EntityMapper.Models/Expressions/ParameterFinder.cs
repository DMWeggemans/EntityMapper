using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;

namespace EntityMapper.Models.Expressions
{
    internal sealed class ParameterFinder : ExpressionVisitor
    {
        public bool FoundParameter { get; private set; }

        public override Expression? Visit(Expression? node)
        {
            if (FoundParameter || node is null)
                return node;

            return base.Visit(node);
        }

        protected override Expression VisitParameter(ParameterExpression node)
        {
            FoundParameter = true;

            return node;
        }
    }
}
