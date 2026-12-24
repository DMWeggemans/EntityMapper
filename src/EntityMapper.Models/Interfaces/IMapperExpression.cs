using System.Linq.Expressions;

namespace EntityMapper.Models.Interfaces
{
    /// <summary>
    /// Represents a projection expression wrapper that can be inspected and expanded for SQL translation.
    /// </summary>
    public interface IMapperExpression
    {
        /// <summary>
        /// Gets the underlying lambda expression tree (the AST representation of the mapping) used for projection and SQL expansion.
        /// </summary>
        LambdaExpression RawExpression { get; }

        /// <summary>
        /// Gets whether a specific source object was attached when creating this mapper.
        /// </summary>
        bool HasBoundSource { get; }
    }
}
