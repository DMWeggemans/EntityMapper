using System.Linq.Expressions;

namespace EntityMapper.Models.Scopes
{
    /// <summary>
    /// Manages guarded <see cref="AsyncLocal{T}"/> projection scopes across synchronous and asynchronous repository calls.
    /// </summary>
    public static class MappingScope
    {
        private static readonly AsyncLocal<MappingScopeData?> CurrentScope = new AsyncLocal<MappingScopeData?>();

        /// <summary>
        /// Gets the active <see cref="MappingScopeData"/> for the current async execution flow, if any.
        /// </summary>
        public static MappingScopeData? Current
            => CurrentScope.Value;

        /// <summary>
        /// Replaces the current scope with <paramref name="nextScope"/> and returns the previous one.
        /// </summary>
        public static MappingScopeData? Swap(MappingScopeData? nextScope)
        {
            MappingScopeData? previousScope = CurrentScope.Value;
            CurrentScope.Value = nextScope;
            return previousScope;
        }

        /// <summary>
        /// Restores a previously saved scope.
        /// </summary>
        public static void Restore(MappingScopeData? previousScope)
            => CurrentScope.Value = previousScope;

        /// <summary>
        /// Executes a synchronous repository action inside a mapping scope and requires the EF hook to capture a result.
        /// </summary>
        public static TResult Execute<TResult>(LambdaExpression projection, Type sourceType, Func<object?> action)
        {
            ArgumentNullException.ThrowIfNull(projection);
            ArgumentNullException.ThrowIfNull(sourceType);
            ArgumentNullException.ThrowIfNull(action);

            MappingScopeData scopeData = new MappingScopeData(sourceType, typeof(TResult), projection);
            MappingScopeData? previousScope = Swap(scopeData);
            try
            {
                _ = action();
            }
            finally
            {
                Restore(previousScope);
            }

            if (!scopeData.HasCapturedResult)
                throw new InvalidOperationException($"No EF Core query targeting '{sourceType.Name}' was intercepted during the mapped repository call. Ensure DbContextOptionsBuilder.UseMapping() is configured.");

            return CastCapturedResult<TResult>(scopeData);
        }

        /// <summary>
        /// Executes an asynchronous repository action inside a mapping scope and requires the EF hook to capture a result.
        /// </summary>
        public static async Task<TResult> ExecuteAsync<TResult>(LambdaExpression projection, Type sourceType, Func<Task> action)
        {
            ArgumentNullException.ThrowIfNull(projection);
            ArgumentNullException.ThrowIfNull(sourceType);
            ArgumentNullException.ThrowIfNull(action);

            MappingScopeData scopeData = new MappingScopeData(sourceType, typeof(TResult), projection);
            MappingScopeData? previousScope = Swap(scopeData);
            try
            {
                await action().ConfigureAwait(false);
            }
            finally
            {
                Restore(previousScope);
            }

            if (!scopeData.HasCapturedResult && scopeData.PendingCaptureAsync is not null)
                await scopeData.PendingCaptureAsync(scopeData.CancellationToken).ConfigureAwait(false);

            if (!scopeData.HasCapturedResult)
                throw new InvalidOperationException($"No EF Core query targeting '{sourceType.Name}' was intercepted during the mapped repository call. Ensure DbContextOptionsBuilder.UseMapping() is configured.");

            return CastCapturedResult<TResult>(scopeData);
        }

        private static TResult CastCapturedResult<TResult>(MappingScopeData scopeData)
        {
            object? captured = scopeData.CapturedResult;
            if (captured is null or DBNull)
                return default!;

            if (captured is TResult typed)
                return typed;

            throw new InvalidOperationException(
                $"Captured query result of type '{captured.GetType().FullName}' is not compatible with expected result type '{typeof(TResult).FullName}'.");
        }
    }
}
