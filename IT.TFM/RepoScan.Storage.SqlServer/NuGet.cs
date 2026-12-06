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

        int IWriteNuGet.SavePackage(NuGetPackage package)
        {
            using var writer = DataStorage.StorageFactory.GetStorageWriter();
            return writer.SaveNuGetPackage(package);
        }

        void IWriteNuGet.Cleanup(IEnumerable<int> packageIds)
        {
            using var writer = DataStorage.StorageFactory.GetStorageWriter();
            writer.CleanupNuGetPackages(packageIds);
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
