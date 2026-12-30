using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EntityMapper.Models.Scopes;

namespace EntityMapper.Core.Query;

internal sealed class DeferredAsyncEnumerable<T>(MappingScopeData scopeData) : IAsyncEnumerable<T>
{
    public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
        => new Enumerator(scopeData, cancellationToken);

    private sealed class Enumerator(MappingScopeData scopeData, CancellationToken cancellationToken) : IAsyncEnumerator<T>
    {
        private bool HasExecuted;

        public T Current
            => default!;

        public async ValueTask<bool> MoveNextAsync()
        {
            if (HasExecuted)
                return false;

            HasExecuted = true;

            if (scopeData.PendingCaptureAsync is not null)
            {
                CancellationToken token = scopeData.CancellationToken == default
                    ? cancellationToken
                    : scopeData.CancellationToken;

                await scopeData.PendingCaptureAsync(token).ConfigureAwait(false);
            }

            // Yield 0 items to EF Core's ToListAsync<TSource>().
            // MappingScope.ExecuteAsync returns CastCapturedResult<TResult>(scopeData) from scopeData.CapturedResult.
            return false;
        }

        public ValueTask DisposeAsync()
            => ValueTask.CompletedTask;
    }
}