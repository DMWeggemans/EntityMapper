using EntityMapper.Models.Scopes;
using System.Collections;

namespace EntityMapper.Core.Query
{
    internal sealed class DeferredAsyncEnumerable<T>(MappingScopeData scopeData) : IAsyncEnumerable<T>
    {
        public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
            => new Enumerator(scopeData, cancellationToken);

        private sealed class Enumerator(MappingScopeData scopeData, CancellationToken cancellationToken) : IAsyncEnumerator<T>
        {
            private bool IsInitialized;
            private IEnumerator<T>? ItemsEnumerator;

            public T Current
                => ItemsEnumerator is not null ? ItemsEnumerator.Current : default!;

            public ValueTask DisposeAsync()
            {
                ItemsEnumerator?.Dispose();
                ItemsEnumerator = null;
                return ValueTask.CompletedTask;
            }

            public async ValueTask<bool> MoveNextAsync()
            {
                if (!IsInitialized)
                {
                    IsInitialized = true;

                    if (!scopeData.HasCapturedResult && scopeData.PendingCaptureAsync is not null)
                        await scopeData.PendingCaptureAsync(cancellationToken).ConfigureAwait(false);

                    if (scopeData.CapturedResult is IEnumerable<T> typedItems)
                        ItemsEnumerator = typedItems.GetEnumerator();
                    else if (scopeData.CapturedResult is IEnumerable untypedItems)
                        ItemsEnumerator = untypedItems.Cast<T>().GetEnumerator();
                }

                return ItemsEnumerator?.MoveNext() ?? false;
            }
        }
    }
}