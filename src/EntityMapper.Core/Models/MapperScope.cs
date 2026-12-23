namespace EntityMapper.Core.Models
{
    public sealed class MapperScope(object projection, MapperScope? previous) : IDisposable
    {
        private static readonly AsyncLocal<MapperScope?> CurrentScope = new AsyncLocal<MapperScope?>();

        private readonly MapperScope? _previous = previous;
        private bool _disposed;

        public object Projection { get; } = projection;
        public static MapperScope? Current => CurrentScope.Value;

        public static MapperScope Enter<TProjection>(TProjection projection) where TProjection : notnull
        {
            ArgumentNullException.ThrowIfNull(projection);

            MapperScope? previous = CurrentScope.Value;
            MapperScope scope = new MapperScope(projection, previous);
            CurrentScope.Value = scope;

            return scope;
        }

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
