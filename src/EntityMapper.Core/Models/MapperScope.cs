namespace EntityMapper.Core.Models
{
    /// <summary>
    /// Tracks an ambient projection scope for the current asynchronous execution flow.
    /// </summary>
    public sealed class MapperScope(object projection, MapperScope? previous) : IDisposable
    {
        private static readonly AsyncLocal<MapperScope?> CurrentScope = new AsyncLocal<MapperScope?>();

        private readonly MapperScope? _previous = previous;
        private bool _disposed;

        /// <summary>
        /// Gets the active projection object for the current async context, if any.
        /// </summary>
        public object Projection { get; } = projection;

        /// <summary>
        /// Gets the <see cref="MapperScope"/> active on the current thread or async flow.
        /// </summary>
        public static MapperScope? Current => CurrentScope.Value;

        /// <summary>
        /// Enters a new projection scope for the lifetime of the returned <see cref="MapperScope"/>.
        /// </summary>
        /// <typeparam name="TProjection">The projection type.</typeparam>
        /// <param name="projection">The projection instance to attach to the scope.</param>
        /// <returns>A disposable scope handle that restores the previous scope.</returns>
        public static MapperScope Enter<TProjection>(TProjection projection) where TProjection : notnull
        {
            ArgumentNullException.ThrowIfNull(projection);

            MapperScope? previous = CurrentScope.Value;
            MapperScope scope = new MapperScope(projection, previous);
            CurrentScope.Value = scope;

            return scope;
        }

        /// <summary>
        /// Restores the previous <see cref="MapperScope"/> if this instance is still active.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            if (!ReferenceEquals(CurrentScope.Value, this))
                return;

            CurrentScope.Value = _previous;
        }
    }
}
