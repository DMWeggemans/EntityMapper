using System.Linq.Expressions;

namespace EntityMapper.Core.Models
{
    public sealed class ScopeData(Type sourceType, Type resultType, LambdaExpression projection, object?[]? parameters = null)
    {
        public Type SourceType { get; } = sourceType ?? throw new ArgumentNullException(nameof(sourceType));
        public Type ResultType { get; } = resultType ?? throw new ArgumentNullException(nameof(resultType));
        public LambdaExpression Projection { get; } = projection ?? throw new ArgumentNullException(nameof(projection));
        public object?[] Parameters { get; set; } = parameters ?? [];
    }
}
