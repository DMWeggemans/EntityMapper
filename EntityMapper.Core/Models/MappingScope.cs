namespace EntityMapper.Core.Models
{
    public static class MappingScope
    {
        private static readonly AsyncLocal<ScopeData?> _current = new AsyncLocal<ScopeData?>();
        public static ScopeData? Current => _current.Value;

        public static ScopeData? Swap(ScopeData? next)
        {
            ScopeData? previous = Current;
            _current.Value = next;
            return previous;
        }

        public static void Restore(ScopeData? previous)
            => _current.Value = previous;
    }
}
