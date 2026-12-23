using System.Linq.Expressions;

namespace EntityMapper.Models
{
    /// <summary>
    /// Represents a projection expression wrapper that can be inspected and expanded for SQL translation.
    /// </summary>
    public interface IMapperExpression
    {
        /// <summary>
        /// Gets the underlying lambda expression tree used for projection and SQL expansion.
        /// </summary>
        LambdaExpression RawExpression { get; }

        /// <summary>
        /// Gets a value indicating whether this expression carries a bound source entity instance.
        /// </summary>
        bool HasBoundSource { get; }
    }
}
