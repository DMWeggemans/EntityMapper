using System.Linq.Expressions;

namespace EntityMapper.Core.Models
{
    internal sealed class ExpandedTreeValidator : ExpressionVisitor
    {
        protected override Expression VisitMember(MemberExpression node)
        {
            if (ExpandingVisitor.IsMapperExpressionType(node.Type))
                throw new InvalidOperationException(
                    $"Unexpanded MapperExpression member '{node}' remained after SQL expression expansion.");

            return base.VisitMember(node);
        }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (ExpandingVisitor.IsInMemoryMethod(node.Method))
                throw new InvalidOperationException(
                    $"Unexpanded InMemory() call '{node}' remained after SQL expression expansion.");

            if (ExpandingVisitor.IsMapperCreateMethod(node.Method))
                throw new InvalidOperationException(
                    $"Unexpanded Mapper.Create(...) call '{node}' remained after SQL expression expansion.");

            if (ExpandingVisitor.IsCompileMethod(node.Method))
                throw new InvalidOperationException(
                    $"Expression.Compile() call '{node}' is not allowed inside a SQL projection expression tree.");

            if (ExpandingVisitor.IsMapperExpressionType(node.Type))
                throw new InvalidOperationException(
                    $"Unexpanded MapperExpression call '{node}' remained after SQL expression expansion.");

            return base.VisitMethodCall(node);
        }
    }
}
