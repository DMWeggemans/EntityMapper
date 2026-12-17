namespace EntityMapper.Core.Models
{
    internal static class MappingScope
    {
        public static readonly AsyncLocal<ScopeData> Current = new AsyncLocal<ScopeData>();
    }
}
