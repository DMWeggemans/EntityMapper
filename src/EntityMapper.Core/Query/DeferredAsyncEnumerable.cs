using EntityMapper.Models.Scopes;

namespace EntityMapper.Core.Query
{
    internal sealed class DeferredAsyncEnumerable<T>(MappingScopeData scopeData) : IAsyncEnumerable<T>
    {
        public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
            => new Enumerator(scopeData, cancellationToken);

        private sealed class Enumerator(MappingScopeData scopeData, CancellationToken cancellationToken) : IAsyncEnumerator<T>
        {
            private bool IsInitialized;

            public T Current
                => default!;

            public ValueTask DisposeAsync()
                => ValueTask.CompletedTask;

            public async ValueTask<bool> MoveNextAsync()
            {
                if (IsInitialized)
                    return false;

                IsInitialized = true;
                if (!scopeData.HasCapturedResult && scopeData.PendingCaptureAsync is not null)
                    await scopeData.PendingCaptureAsync(cancellationToken).ConfigureAwait(false);

                return false;
            }
        }
    }
}
