using System.Linq.Expressions;

namespace EntityMapper.Models.Expressions
{
    /// <summary>
    /// Swaps parameter placeholders inside an expression tree for replacement expressions.
    /// </summary>
    public sealed class ParameterReplacer : ExpressionVisitor
    {
        private readonly ParameterExpression? TargetParameter;
        private readonly Expression? ReplacementExpression;

        private readonly IReadOnlyDictionary<ParameterExpression, Expression>? ReplacementMap;

        /// <summary>
        /// Creates a replacer that swaps one specific parameter placeholder.
        /// </summary>
        public ParameterReplacer(ParameterExpression targetParameter, Expression replacementExpression)
        {
            TargetParameter = targetParameter
                ?? throw new ArgumentNullException(nameof(targetParameter));

            ReplacementExpression = replacementExpression
                ?? throw new ArgumentNullException(nameof(replacementExpression));
        }

        /// <summary>
        /// Creates a replacer that swaps multiple parameter placeholders using a lookup table.
        /// </summary>
        public ParameterReplacer(IReadOnlyDictionary<ParameterExpression, Expression> replacementMap)
        {
            ReplacementMap = replacementMap
                ?? throw new ArgumentNullException(nameof(replacementMap));
        }

        /// <summary>
        /// Returns a copy of <paramref name="expression"/> with <paramref name="targetParameter"/> replaced.
        /// </summary>
        public static Expression Replace(Expression expression, ParameterExpression targetParameter, Expression replacementExpression)
            => new ParameterReplacer(targetParameter, replacementExpression).Visit(expression
                    ?? throw new ArgumentNullException(nameof(expression)));

        protected override Expression VisitParameter(ParameterExpression node)
        {
            if (TargetParameter is not null && ReferenceEquals(node, TargetParameter))
                return ReplacementExpression!;

            if (ReplacementMap is not null && ReplacementMap.TryGetValue(node, out Expression? replacement))
                return replacement;

            return base.VisitParameter(node);
        }
    }
}
