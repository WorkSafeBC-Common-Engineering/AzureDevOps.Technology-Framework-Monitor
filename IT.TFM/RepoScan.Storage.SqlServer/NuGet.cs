using ProjectData;
using ProjectData.Interfaces;

using RepoScan.DataModels;

using DataStorage = Storage;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RepoScan.Storage.SqlServer
{
    internal class NuGet : IReadNuGet, IWriteNuGet
    {
        #region IReadNuGet Implementation

        async Task<IEnumerable<NuGetFeed>> IReadNuGet.ListFeedsAsync()
        {
            using var operation = GetReader();
            return (await operation.Service.GetNuGetFeedsAsync()).ToArray();
        }

        #endregion

        #region IWriteNuGet Implementation

        async Task<int> IWriteNuGet.SavePackageAsync(NuGetPackage package)
        {
            using var operation = DataStorage.StorageFactory.GetStorageWriter();
            return await operation.Service.SaveNuGetPackageAsync(package);
        }

        async Task IWriteNuGet.CleanupAsync(IEnumerable<int> packageIds)
        {
            using var operation = DataStorage.StorageFactory.GetStorageWriter();
            await operation.Service.CleanupNuGetPackagesAsync(packageIds);
        }

        #endregion

        #region Private Methods

        private static DataStorage.StorageOperation<IStorageReader> GetReader()
        {
            return DataStorage.StorageFactory.GetStorageReader();
        }

        #endregion
    }
}
