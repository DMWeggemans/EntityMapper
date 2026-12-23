using System.Linq.Expressions;

namespace EntityMapper.Core.Models
{
    /// <summary>
    /// Rewrites <see cref="ParameterExpression"/> nodes within an expression tree using single or map-based replacements.
    /// </summary>
    public sealed class ParameterReplacer : ExpressionVisitor
    {
        private readonly ParameterExpression? _target;
        private readonly Expression? _replacement;
        private readonly IReadOnlyDictionary<ParameterExpression, Expression>? _replacements;

        /// <summary>
        /// Initializes a replacer that swaps a single target parameter for a replacement expression.
        /// </summary>
        /// <param name="target">The parameter node to replace.</param>
        /// <param name="replacement">The expression to substitute in place of <paramref name="target"/>.</param>
        public ParameterReplacer(ParameterExpression target, Expression replacement)
        {
            _target = target ?? throw new ArgumentNullException(nameof(target));
            _replacement = replacement ?? throw new ArgumentNullException(nameof(replacement));
        }

        /// <summary>
        /// Initializes a replacer using a dictionary of parameter-to-expression substitutions.
        /// </summary>
        /// <param name="replacements">Mapping from source parameters to replacement expressions.</param>
        public ParameterReplacer(IReadOnlyDictionary<ParameterExpression, Expression> replacements)
        {
            _replacements = replacements ?? throw new ArgumentNullException(nameof(replacements));
        }

        /// <summary>
        /// Replaces all occurrences of <paramref name="target"/> in <paramref name="expression"/> with <paramref name="replacement"/>.
        /// </summary>
        /// <param name="expression">The expression tree to rewrite.</param>
        /// <param name="target">The parameter node to replace.</param>
        /// <param name="replacement">The expression to insert.</param>
        /// <returns>The rewritten expression tree.</returns>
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
