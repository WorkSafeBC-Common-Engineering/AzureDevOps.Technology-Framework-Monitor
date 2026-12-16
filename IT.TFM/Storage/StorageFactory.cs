using Microsoft.Extensions.DependencyInjection;

using ProjectData;
using ProjectData.Interfaces;

using System;

namespace Storage
{
    public static class StorageFactory
    {
        public static StorageOperation<IStorageWriter> GetStorageWriter()
        {
            return GetStorageWriter(Settings.Storage, Settings.Configuration);
        }

        public static StorageOperation<IStorageReader> GetStorageReader()
        {
            return GetStorageReader(Settings.Storage, Settings.Configuration);
        }

        internal static StorageOperation<IStorageWriter> GetStorageWriter(object storageKey, string configuration)
        {
            return CreateOperation<IStorageWriter>(storageKey, writer => writer.Initialize(configuration));
        }

        internal static StorageOperation<IStorageReader> GetStorageReader(object storageKey, string configuration)
        {
            return CreateOperation<IStorageReader>(storageKey, reader => reader.Initialize(configuration));
        }

        private static StorageOperation<T> CreateOperation<T>(object storageKey, Action<T> initialize) where T : class
        {
            var scope = ServiceProviderAccessor.CreateScope();
            try
            {
                var service = scope.ServiceProvider.GetRequiredKeyedService<T>(storageKey);
                initialize(service);
                return new StorageOperation<T>(scope, service);
            }
            catch
            {
                scope.Dispose();
                throw;
            }
        }
    }
}
