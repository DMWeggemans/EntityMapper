using System.Collections.Concurrent;
using System.Linq.Expressions;

namespace EntityMapper.Core.Caching
{
    /// <summary>
    /// Caches compiled in-memory projection delegates up to a fixed entry limit.
    /// </summary>
    public static class MappingCache
    {
        private const int MaxCompiledEntries = 256;
        private static readonly ConcurrentDictionary<string, Delegate> CompiledDelegates = new ConcurrentDictionary<string, Delegate>(StringComparer.Ordinal);

        /// <summary>
        /// Returns a cached compiled delegate for <paramref name="cacheKey"/> or compiles and caches <paramref name="expression"/>.
        /// </summary>
        public static Func<TSource, TResult> GetOrCompile<TSource, TResult>(string cacheKey, Expression<Func<TSource, TResult>> expression)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(cacheKey);
            ArgumentNullException.ThrowIfNull(expression);
            if (CompiledDelegates.TryGetValue(cacheKey, out Delegate? existingDelegate) && existingDelegate is Func<TSource, TResult> typedDelegate)
                return typedDelegate;

            Func<TSource, TResult> compiledDelegate = expression.Compile();
            if (CompiledDelegates.Count < MaxCompiledEntries)
                CompiledDelegates.TryAdd(cacheKey, compiledDelegate);

            return compiledDelegate;
        }

        /// <summary>
        /// Clears all cached compiled delegates.
        /// </summary>
        public static void Clear()
            => CompiledDelegates.Clear();
    }
}
