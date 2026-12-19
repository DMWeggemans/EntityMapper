using System.Linq.Expressions;

namespace EntityMapper.Models
{
    public interface IMapperExpression
    {
        LambdaExpression RawExpression { get; }
        bool HasBoundSource { get; }
    }
}
