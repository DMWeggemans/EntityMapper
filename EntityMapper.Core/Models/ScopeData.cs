using System.Linq.Expressions;

namespace EntityMapper.Core.Models
{
    public sealed class ScopeData
    {
        public required LambdaExpression Selector { get; init; }
        public object? Result { get; set; }
    }
}
