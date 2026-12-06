using ProjectData;
using ProjectData.Interfaces;

using RepoScan.DataModels;

using DataStorage = Storage;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace RepoScan.Storage.SqlServer
{
    internal class NuGet : IReadNuGet, IWriteNuGet
    {
        #region IReadNuGet Implementation

        async Task<IEnumerable<NuGetFeed>> IReadNuGet.ListFeedsAsync()
        {
            using var reader = GetReader();
            return await reader.GetNuGetFeedsAsync();
        }

        #endregion

        #region IWriteNuGet Implementation

        async Task<int> IWriteNuGet.SavePackageAsync(NuGetPackage package)
        {
            using var writer = DataStorage.StorageFactory.GetStorageWriter();
            return await writer.SaveNuGetPackageAsync(package);
        }

        async Task IWriteNuGet.CleanupAsync(IEnumerable<int> packageIds)
        {
            using var writer = DataStorage.StorageFactory.GetStorageWriter();
            await writer.CleanupNuGetPackagesAsync(packageIds);
        }

        #endregion

        #region Private Methods

        private static IStorageReader GetReader()
        {
            return DataStorage.StorageFactory.GetStorageReader();
        }

        #endregion
    }
}
