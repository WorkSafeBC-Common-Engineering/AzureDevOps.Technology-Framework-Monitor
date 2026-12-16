using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

using Microsoft.Extensions.DependencyInjection;
using Moq;
using ProjectData;
using ProjectData.Interfaces;
using Storage;

namespace PythonVersionUnitTests
{
    [Collection("Console logging")]
    public class StorageLifetimeTests
    {
        [Fact]
        public void Factory_UsesRequestedKeyAndConfigurationForReaderAndWriter()
        {
            var selected = new LifetimeCounts();
            var other = new LifetimeCounts();
            using var provider = CreateProvider(selected, services =>
            {
                services.AddKeyedScoped<IStorageReader>("other", (scope, _) => CreateReader(scope, other));
                services.AddKeyedScoped<IStorageWriter>("other", (scope, _) => CreateWriter(scope, other));
            });
            ServiceProviderAccessor.Initialize(provider);

            using (var reader = StorageFactory.GetStorageReader("storage", "synthetic reader configuration"))
            using (var writer = StorageFactory.GetStorageWriter("storage", "synthetic writer configuration"))
            {
                Assert.Equal("synthetic reader configuration", selected.ReaderConfiguration);
                Assert.Equal("synthetic writer configuration", selected.WriterConfiguration);
                Assert.NotNull(reader.Service);
                Assert.NotNull(writer.Service);
                Assert.Equal(0, selected.ReadersDisposed);
                Assert.Equal(0, selected.WritersDisposed);
            }

            Assert.Equal(1, selected.ReadersDisposed);
            Assert.Equal(1, selected.WritersDisposed);
            Assert.Equal(2, selected.ContextsDisposed);
            Assert.Equal(0, other.ReadersCreated);
            Assert.Equal(0, other.WritersCreated);
            provider.Dispose();
            Assert.Equal(1, selected.ReadersDisposed);
            Assert.Equal(1, selected.WritersDisposed);
            Assert.Equal(2, selected.ContextsDisposed);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Factory_InitializationFailureDisposesServiceAndDependency(bool writer)
        {
            var counts = new LifetimeCounts { InitializationError = new InvalidOperationException("Synthetic initialization failure") };
            using var provider = CreateProvider(counts);
            ServiceProviderAccessor.Initialize(provider);

            var exception = Assert.Throws<InvalidOperationException>(() =>
            {
                if (writer)
                {
                    using var operation = StorageFactory.GetStorageWriter("storage", "synthetic");
                }
                else
                {
                    using var operation = StorageFactory.GetStorageReader("storage", "synthetic");
                }
            });

            Assert.Same(counts.InitializationError, exception);
            Assert.Equal(writer ? 0 : 1, counts.ReadersDisposed);
            Assert.Equal(writer ? 1 : 0, counts.WritersDisposed);
            Assert.Equal(1, counts.ContextsDisposed);
            provider.Dispose();
            Assert.Equal(1, counts.ContextsDisposed);
        }

        [Fact]
        public void Factory_ResolutionFailureDisposesAlreadyCreatedDependencies()
        {
            var counts = new LifetimeCounts();
            var expected = new InvalidOperationException("Synthetic construction failure");
            using var provider = CreateProvider(counts, services =>
                services.AddKeyedScoped<IStorageReader>("broken", (scope, _) =>
                {
                    scope.GetRequiredService<TrackingContext>();
                    throw expected;
                }));
            ServiceProviderAccessor.Initialize(provider);

            var exception = Assert.Throws<InvalidOperationException>(() => StorageFactory.GetStorageReader("broken", "synthetic"));

            Assert.Same(expected, exception);
            Assert.Equal(1, counts.ContextsDisposed);
            provider.Dispose();
            Assert.Equal(1, counts.ContextsDisposed);
        }

        [Fact]
        public void Factory_MissingKeyThrowsWithoutCreatingAService()
        {
            var counts = new LifetimeCounts();
            using var provider = CreateProvider(counts);
            ServiceProviderAccessor.Initialize(provider);

            Assert.Throws<InvalidOperationException>(() => StorageFactory.GetStorageReader("missing", "synthetic"));
            Assert.Equal(0, counts.ReadersCreated);
            Assert.Equal(0, counts.ContextsCreated);
        }

        [Fact]
        public async Task Operation_FailureAfterAwaitDisposesWriterAndDependency()
        {
            var counts = new LifetimeCounts();
            var expected = new InvalidOperationException("Synthetic write failure");
            counts.WriteResult = Task.FromException(expected);
            using var provider = CreateProvider(counts);
            ServiceProviderAccessor.Initialize(provider);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                using var operation = StorageFactory.GetStorageWriter("storage", "synthetic");
                await operation.Service.DeletePipelineAsync(42);
            });

            Assert.Same(expected, exception);
            Assert.Equal(1, counts.WritersDisposed);
            Assert.Equal(1, counts.ContextsDisposed);
        }

        [Fact]
        public async Task Operation_RemainsAliveUntilAwaitedWorkCompletes()
        {
            var counts = new LifetimeCounts();
            var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            counts.WriteResult = completion.Task;
            using var provider = CreateProvider(counts);
            ServiceProviderAccessor.Initialize(provider);

            async Task WriteAsync()
            {
                using var operation = StorageFactory.GetStorageWriter("storage", "synthetic");
                await operation.Service.DeletePipelineAsync(42);
            }

            var work = WriteAsync();
            Assert.False(work.IsCompleted);
            Assert.Equal(0, counts.WritersDisposed);
            Assert.Equal(0, counts.ContextsDisposed);
            completion.SetResult();
            await work;
            Assert.Equal(1, counts.WritersDisposed);
            Assert.Equal(1, counts.ContextsDisposed);
        }

        [Fact]
        public async Task ParallelOperations_UseDistinctContextsAndDisposeEachOnce()
        {
            var counts = new LifetimeCounts();
            using var provider = CreateProvider(counts);
            ServiceProviderAccessor.Initialize(provider);

            await Parallel.ForEachAsync(Enumerable.Range(0, 32), async (_, _) =>
            {
                using var operation = StorageFactory.GetStorageWriter("storage", "synthetic");
                await operation.Service.DeletePipelineAsync(42);
            });

            Assert.Equal(32, counts.WritersCreated);
            Assert.Equal(32, counts.WritersDisposed);
            Assert.Equal(32, counts.ContextsCreated);
            Assert.Equal(32, counts.ContextIds.Distinct().Count());
            Assert.Equal(32, counts.ContextsDisposed);
            Assert.All(counts.ContextDisposalCounts.Values, value => Assert.Equal(1, value));
        }

        [Fact]
        public async Task Operation_DisposeAsyncUsesAsyncDependencyDisposalAndIsIdempotent()
        {
            var counts = new LifetimeCounts();
            using var provider = CreateProvider(counts);
            ServiceProviderAccessor.Initialize(provider);
            var operation = StorageFactory.GetStorageReader("storage", "synthetic");

            await operation.DisposeAsync();
            await operation.DisposeAsync();
            operation.Dispose();

            Assert.Equal(1, counts.ReadersDisposed);
            Assert.Equal(1, counts.AsyncContextsDisposed);
            Assert.Equal(0, counts.ContextsDisposed);
            Assert.Throws<ObjectDisposedException>(() => operation.Service);
            provider.Dispose();
            Assert.Equal(1, counts.ReadersDisposed);
            Assert.Equal(1, counts.AsyncContextsDisposed);
        }

        [Fact]
        public void Operation_DisposeIsIdempotentAndRejectsSubsequentServiceAccess()
        {
            var counts = new LifetimeCounts();
            using var provider = CreateProvider(counts);
            ServiceProviderAccessor.Initialize(provider);
            var operation = StorageFactory.GetStorageReader("storage", "synthetic");

            operation.Dispose();
            operation.Dispose();

            Assert.Equal(1, counts.ReadersDisposed);
            Assert.Equal(1, counts.ContextsDisposed);
            Assert.Throws<ObjectDisposedException>(() => operation.Service);
        }

        [Fact]
        public async Task MaterializedResults_CanBeConsumedAfterOperationDisposal()
        {
            var counts = new LifetimeCounts();
            using var provider = CreateProvider(counts);
            ServiceProviderAccessor.Initialize(provider);
            string[] result;
            using (var operation = StorageFactory.GetStorageReader("storage", "synthetic"))
            {
                result = (await operation.Service.GetRepositoryIdsAsync()).ToArray();
            }

            Assert.Equal(["synthetic repository"], result);
            Assert.Equal(1, counts.ReadersDisposed);
            Assert.Equal(1, counts.ContextsDisposed);
        }

        [Theory]
        [InlineData(10)]
        [InlineData(100)]
        [InlineData(1000)]
        public void CompletedOperations_AreCollectibleWhileRootProviderRemainsAlive(int operationCount)
        {
            var counts = new LifetimeCounts();
            using var provider = CreateProvider(counts);
            ServiceProviderAccessor.Initialize(provider);

            CreateAndDisposeOperations(operationCount);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            Assert.Equal(operationCount, counts.ReadersDisposed);
            Assert.Equal(operationCount, counts.WritersDisposed);
            Assert.Equal(operationCount * 2, counts.ContextsDisposed);
            Assert.All(counts.Readers, reference => Assert.False(reference.TryGetTarget(out _)));
            Assert.All(counts.Writers, reference => Assert.False(reference.TryGetTarget(out _)));
            Assert.All(counts.Contexts, reference => Assert.False(reference.TryGetTarget(out _)));
            GC.KeepAlive(provider);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void CreateAndDisposeOperations(int count)
        {
            for (var index = 0; index < count; index++)
            {
                using var reader = StorageFactory.GetStorageReader("storage", "synthetic");
                using var writer = StorageFactory.GetStorageWriter("storage", "synthetic");
            }
        }

        private static ServiceProvider CreateProvider(LifetimeCounts counts, Action<IServiceCollection>? configure = null)
        {
            var services = new ServiceCollection();
            services.AddScoped(_ => new TrackingContext(counts));
            services.AddKeyedScoped<IStorageReader>("storage", (scope, _) => CreateReader(scope, counts));
            services.AddKeyedScoped<IStorageWriter>("storage", (scope, _) => CreateWriter(scope, counts));
            configure?.Invoke(services);
            return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        }

        private static IStorageReader CreateReader(IServiceProvider scope, LifetimeCounts counts)
        {
            var context = scope.GetRequiredService<TrackingContext>();
            var mock = new Mock<IStorageReader>(MockBehavior.Strict);
            mock.Setup(reader => reader.Initialize(It.IsAny<string>())).Callback<string>(configuration =>
            {
                counts.ReaderConfiguration = configuration;
                if (counts.InitializationError != null)
                {
                    throw counts.InitializationError;
                }
            });
            mock.Setup(reader => reader.GetRepositoryIdsAsync()).Returns(() => Task.FromResult(context.RepositoryIds()));
            mock.Setup(reader => reader.Dispose()).Callback(() => Interlocked.Increment(ref counts.ReadersDisposed));
            var reader = mock.Object;
            Interlocked.Increment(ref counts.ReadersCreated);
            counts.Readers.Add(new WeakReference<IStorageReader>(reader));
            return reader;
        }

        private static IStorageWriter CreateWriter(IServiceProvider scope, LifetimeCounts counts)
        {
            var context = scope.GetRequiredService<TrackingContext>();
            var mock = new Mock<IStorageWriter>(MockBehavior.Strict);
            mock.Setup(writer => writer.Initialize(It.IsAny<string>())).Callback<string>(configuration =>
            {
                counts.WriterConfiguration = configuration;
                if (counts.InitializationError != null)
                {
                    throw counts.InitializationError;
                }
            });
            mock.Setup(writer => writer.DeletePipelineAsync(42)).Returns(() =>
            {
                context.EnsureAlive();
                return counts.WriteResult;
            });
            mock.Setup(writer => writer.Dispose()).Callback(() => Interlocked.Increment(ref counts.WritersDisposed));
            var writer = mock.Object;
            Interlocked.Increment(ref counts.WritersCreated);
            counts.Writers.Add(new WeakReference<IStorageWriter>(writer));
            return writer;
        }

        private sealed class LifetimeCounts
        {
            public int ReadersCreated;
            public int WritersCreated;
            public int ReadersDisposed;
            public int WritersDisposed;
            public int ContextsCreated;
            public int ContextsDisposed;
            public int AsyncContextsDisposed;
            public string? ReaderConfiguration;
            public string? WriterConfiguration;
            public Exception? InitializationError;
            public Task WriteResult = Task.CompletedTask;
            public ConcurrentBag<WeakReference<IStorageReader>> Readers { get; } = [];
            public ConcurrentBag<WeakReference<IStorageWriter>> Writers { get; } = [];
            public ConcurrentBag<WeakReference<TrackingContext>> Contexts { get; } = [];
            public ConcurrentBag<Guid> ContextIds { get; } = [];
            public ConcurrentDictionary<Guid, int> ContextDisposalCounts { get; } = new();
        }

        private sealed class TrackingContext : IDisposable, IAsyncDisposable
        {
            private readonly LifetimeCounts counts;
            private readonly Guid id = Guid.NewGuid();
            private bool disposed;

            public TrackingContext(LifetimeCounts counts)
            {
                this.counts = counts;
                Interlocked.Increment(ref counts.ContextsCreated);
                counts.Contexts.Add(new WeakReference<TrackingContext>(this));
                counts.ContextIds.Add(id);
            }

            public IEnumerable<string> RepositoryIds()
            {
                EnsureAlive();
                yield return "synthetic repository";
            }

            public void EnsureAlive()
            {
                ObjectDisposedException.ThrowIf(disposed, this);
            }

            public void Dispose()
            {
                disposed = true;
                Interlocked.Increment(ref counts.ContextsDisposed);
                counts.ContextDisposalCounts.AddOrUpdate(id, 1, (_, count) => count + 1);
            }

            public ValueTask DisposeAsync()
            {
                disposed = true;
                Interlocked.Increment(ref counts.AsyncContextsDisposed);
                counts.ContextDisposalCounts.AddOrUpdate(id, 1, (_, count) => count + 1);
                return ValueTask.CompletedTask;
            }
        }
    }
}
