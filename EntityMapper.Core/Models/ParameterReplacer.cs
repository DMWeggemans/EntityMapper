using System.Linq.Expressions;

namespace EntityMapper.Core.Models
{
    public sealed class ParameterReplacer : ExpressionVisitor
    {
        private readonly ParameterExpression? _target;
        private readonly Expression? _replacement;
        private readonly IReadOnlyDictionary<ParameterExpression, Expression>? _replacements;

        public ParameterReplacer(ParameterExpression target, Expression replacement)
        {
            _target = target ?? throw new ArgumentNullException(nameof(target));
            _replacement = replacement ?? throw new ArgumentNullException(nameof(replacement));
        }

        public ParameterReplacer(IReadOnlyDictionary<ParameterExpression, Expression> replacements)
        {
            _replacements = replacements ?? throw new ArgumentNullException(nameof(replacements));
        }

        public static Expression Replace(Expression expression, ParameterExpression target, Expression replacement)
            => new ParameterReplacer(target, replacement).Visit(expression);

        protected override Expression VisitParameter(ParameterExpression node)
        {
            if (_target is not null && ReferenceEquals(node, _target))
                return _replacement!;

            if (_replacements is not null && _replacements.TryGetValue(node, out Expression? replacement))
                return replacement;

            return base.VisitParameter(node);
        }
    }
}
