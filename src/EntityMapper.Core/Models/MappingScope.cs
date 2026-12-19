using System.Linq.Expressions;

namespace EntityMapper.Core.Models
{
    public static class MappingScope
    {
        private static readonly AsyncLocal<MappingScopeData?> _current = new();

        public static MappingScopeData? Current => _current.Value;

        public static MappingScopeData? Swap(MappingScopeData? next)
        {
            MappingScopeData? previous = _current.Value;
            _current.Value = next;
            return previous;
        }

        public static void Restore(MappingScopeData? previous)
            => _current.Value = previous;

        public static TResult Execute<TResult>(
            LambdaExpression projection,
            Type sourceType,
            Func<object?> action)
        {
            ArgumentNullException.ThrowIfNull(projection);
            ArgumentNullException.ThrowIfNull(sourceType);
            ArgumentNullException.ThrowIfNull(action);

            MappingScopeData scope = new(sourceType, typeof(TResult), projection);
            MappingScopeData? previous = Swap(scope);
            try
            {
                _ = action();
            }
            finally
            {
                Restore(previous);
            }

            if (!scope.HasCapturedResult)
                throw new InvalidOperationException(
                    $"No EF Core query targeting '{sourceType.Name}' was intercepted during the mapped repository call. " +
                    "Ensure DbContextOptionsBuilder.UseMapping() is configured.");

            return (TResult)scope.CapturedResult!;
        }

        public static async Task<TResult> ExecuteAsync<TResult>(
            LambdaExpression projection,
            Type sourceType,
            Func<Task> action)
        {
            ArgumentNullException.ThrowIfNull(projection);
            ArgumentNullException.ThrowIfNull(sourceType);
            ArgumentNullException.ThrowIfNull(action);

            MappingScopeData scope = new(sourceType, typeof(TResult), projection);
            MappingScopeData? previous = Swap(scope);
            try
            {
                await action().ConfigureAwait(false);
            }
            finally
            {
                Restore(previous);
            }

            if (!scope.HasCapturedResult)
                throw new InvalidOperationException(
                    $"No EF Core query targeting '{sourceType.Name}' was intercepted during the mapped repository call. " +
                    "Ensure DbContextOptionsBuilder.UseMapping() is configured.");

            return (TResult)scope.CapturedResult!;
        }
    }
}
