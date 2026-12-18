using EntityMapper.Core.Models;

namespace EntityMapper.Core.Functions
{
    public static partial class MapperFunctions
    {
        public static async Task<TResult> RunScopeAsync<TResult>(ScopeData scope, Func<Task<TResult>> action)
        {
            ArgumentNullException.ThrowIfNull(scope);
            ArgumentNullException.ThrowIfNull(action);

            ScopeData? previous = MappingScope.Swap(scope);
            try
            {
                return await action().ConfigureAwait(false);
            }
            finally
            {
                MappingScope.Restore(previous);
            }
        }

        public static TResult RunScope<TResult>(ScopeData scope, Func<TResult> action)
        {
            ArgumentNullException.ThrowIfNull(scope);
            ArgumentNullException.ThrowIfNull(action);

            ScopeData? previous = MappingScope.Swap(scope);
            try
            {
                return action();
            }
            finally
            {
                MappingScope.Restore(previous);
            }
        }
    }
}
