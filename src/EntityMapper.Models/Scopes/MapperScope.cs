namespace EntityMapper.Models.Scopes
{
    /// <summary>
    /// Tracks a disposable ambient projection scope for the current asynchronous execution flow.
    /// </summary>
    public sealed class MapperScope : IDisposable
    {
        private static readonly AsyncLocal<MapperScope?> CurrentScope = new AsyncLocal<MapperScope?>();

        private readonly MapperScope? PreviousScope;
        private bool IsDisposed;

        private MapperScope(object projection, MapperScope? previousScope)
        {
            Projection = projection;
            PreviousScope = previousScope;
        }

        /// <summary>
        /// Gets the active projection object attached to this scope.
        /// </summary>
        public object Projection { get; }

        /// <summary>
        /// Gets the <see cref="MapperScope"/> active on the current async flow, if any.
        /// </summary>
        public static MapperScope? Current
            => CurrentScope.Value;

        /// <summary>
        /// Enters a new ambient projection scope until the returned <see cref="MapperScope"/> is disposed.
        /// </summary>
        public static MapperScope Enter<TProjection>(TProjection projection) where TProjection : notnull
        {
            ArgumentNullException.ThrowIfNull(projection);

            MapperScope? previousScope = CurrentScope.Value;
            MapperScope scope = new MapperScope(projection, previousScope);
            CurrentScope.Value = scope;

            return scope;
        }

        /// <summary>
        /// Restores the previous scope if this scope is still active.
        /// </summary>
        public void Dispose()
        {
            if (IsDisposed)
                return;

            IsDisposed = true;
            if (!ReferenceEquals(CurrentScope.Value, this))
                return;

            CurrentScope.Value = PreviousScope;
        }
    }
}
