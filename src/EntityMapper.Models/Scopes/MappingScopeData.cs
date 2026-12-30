using System.Linq.Expressions;

namespace EntityMapper.Models.Scopes
{
    /// <summary>
    /// Holds the projection metadata and captured query result for a single mapped repository call.
    /// </summary>
    public sealed class MappingScopeData(Type sourceType, Type resultType, LambdaExpression projection)
    {
        /// <summary>
        /// Gets the source entity type being queried.
        /// </summary>
        public Type SourceType { get; } = sourceType
                ?? throw new ArgumentNullException(nameof(sourceType));

        /// <summary>
        /// Gets the target projected result type.
        /// </summary>  
        public Type ResultType { get; } = resultType
                ?? throw new ArgumentNullException(nameof(resultType));

        /// <summary>
        /// Gets the projection lambda to apply during SQL translation.
        /// </summary>
        public LambdaExpression Projection { get; } = projection
                ?? throw new ArgumentNullException(nameof(projection));

        /// <summary>
        /// Gets or sets whether the EF Core query hook captured a result for this scope.
        /// </summary>
        public bool HasCapturedResult { get; set; }

        /// <summary>
        /// Gets or sets the result captured by the EF Core query hook.
        /// </summary>
        public object? CapturedResult { get; set; }

        /// <summary>
        /// Optional deferred async capture hook invoked when a consumer materializes a placeholder result.
        /// </summary>
        public Func<CancellationToken, Task>? PendingCaptureAsync { get; set; }

        /// <summary>
        /// Gets or sets the cancellation token associated with the active scope, if any.
        /// </summary>
        public CancellationToken CancellationToken { get; set; }
    }
}
