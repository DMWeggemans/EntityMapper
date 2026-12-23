using System.Collections.Concurrent;
using System.Linq.Expressions;

namespace EntityMapper.Core.Models
{
    /// <summary>
    /// Provides a bounded cache for compiled projection delegates keyed by expression identifier.
    /// </summary>
    public static class MappingCache
    {
        private const int MaxCompiledEntries = 256;
        private static readonly ConcurrentDictionary<string, Delegate> _compiled = new ConcurrentDictionary<string, Delegate>();

        /// <summary>
        /// Retrieves a cached compiled delegate for <paramref name="key"/> or compiles and caches <paramref name="expression"/>.
        /// </summary>
        /// <typeparam name="TSource">The source entity type.</typeparam>
        /// <typeparam name="TResult">The projected result type.</typeparam>
        /// <param name="key">Cache lookup key for the expression.</param>
        /// <param name="expression">Expression tree to compile on a cache miss.</param>
        /// <returns>A compiled delegate matching <paramref name="expression"/>.</returns>
        public static Func<TSource, TResult> GetOrCompile<TSource, TResult>(string key, Expression<Func<TSource, TResult>> expression)
        {
            if (_compiled.TryGetValue(key, out Delegate? existing) && existing is Func<TSource, TResult> typed)
                return typed;

            Func<TSource, TResult> compiled = expression.Compile();
            if (_compiled.Count < MaxCompiledEntries)
                _compiled.TryAdd(key, compiled);

            return compiled;
        }

        /// <summary>
        /// Removes all cached compiled delegates.
        /// </summary>
        public static void Clear()
            => _compiled.Clear();
    }
}
