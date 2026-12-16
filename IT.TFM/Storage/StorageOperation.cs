using Microsoft.Extensions.DependencyInjection;

using System;
using System.Threading;
using System.Threading.Tasks;

namespace Storage
{
    // Dispose the operation, not its service: the scope owns the service and its dependencies.
    public sealed class StorageOperation<T> : IDisposable, IAsyncDisposable where T : class
    {
        private IServiceScope scope;
        private T service;

        internal StorageOperation(IServiceScope scope, T service)
        {
            this.scope = scope;
            this.service = service;
        }

        public T Service => service ?? throw new ObjectDisposedException(nameof(StorageOperation<T>));

        public void Dispose()
        {
            var ownedScope = Interlocked.Exchange(ref scope, null);
            service = null;
            ownedScope?.Dispose();
        }

        public async ValueTask DisposeAsync()
        {
            var ownedScope = Interlocked.Exchange(ref scope, null);
            service = null;
            if (ownedScope is IAsyncDisposable asyncScope)
            {
                await asyncScope.DisposeAsync();
            }
            else
            {
                ownedScope?.Dispose();
            }
        }
    }
}
