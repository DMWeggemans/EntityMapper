using System.Collections.Concurrent;
using System.Linq.Expressions;

namespace EntityMapper.Core.Models
{
    public static class MappingCache
    {
        private const int MaxCompiledEntries = 256;
        private static readonly ConcurrentDictionary<string, Delegate> _compiled = new ConcurrentDictionary<string, Delegate>();

        public static Func<TSource, TResult> GetOrCompile<TSource, TResult>(string key, Expression<Func<TSource, TResult>> expression)
        {
            if (_compiled.TryGetValue(key, out Delegate? existing) && existing is Func<TSource, TResult> typed)
                return typed;

            Func<TSource, TResult> compiled = expression.Compile();
            if (_compiled.Count < MaxCompiledEntries)
                _compiled.TryAdd(key, compiled);

            return compiled;
        }

        public static void Clear()
            => _compiled.Clear();
    }
}
