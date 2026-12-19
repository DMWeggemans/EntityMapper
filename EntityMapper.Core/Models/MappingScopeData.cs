using System.Linq.Expressions;

namespace EntityMapper.Core.Models
{
    public sealed class MappingScopeData(Type sourceType, Type resultType, LambdaExpression projection)
    {
        public Type SourceType { get; } = sourceType ?? throw new ArgumentNullException(nameof(sourceType));
        public Type ResultType { get; } = resultType ?? throw new ArgumentNullException(nameof(resultType));
        public LambdaExpression Projection { get; } = projection ?? throw new ArgumentNullException(nameof(projection));
        public bool HasCapturedResult { get; set; }
        public object? CapturedResult { get; set; }
    }
}
