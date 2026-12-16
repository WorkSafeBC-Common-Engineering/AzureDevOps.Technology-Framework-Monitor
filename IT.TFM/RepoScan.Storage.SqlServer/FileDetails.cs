using ProjectData.Interfaces;

using RepoScan.DataModels;

using DataStorage = Storage;
using System.Threading.Tasks;

namespace RepoScan.Storage.SqlServer
{
    public class FileDetails : IWriteFileDetails
    {
        private readonly Microsoft.Extensions.Logging.ILogger<ProjectData.FileItem> fileLogger;

        public FileDetails(Microsoft.Extensions.Logging.ILogger<ProjectData.FileItem> fileLogger)
        {
            System.ArgumentNullException.ThrowIfNull(fileLogger);
            this.fileLogger = fileLogger;
        }

        #region IWriteFileDetails Implementation

        async Task IWriteFileDetails.WriteAsync(DataModels.FileDetails item, bool forceDetails)
        {
            using var operation = GetWriter();
            var writer = operation.Service;
            var fileItem = new ProjectData.FileItem(fileLogger)
            {
                Id = item.Id,
                Url = item.Url,
                FileType = item.FileType,
                Path = item.Path,
                CommitId = item.CommitId
            };

            foreach (var filteredItem in item.FilteredItems)
            {
                fileItem.FilteredItems.Add(filteredItem.Key, filteredItem.Value);
            }

            foreach (var property in item.Properties)
            {
                fileItem.AddProperty(property.Key, property.Value);
            }

            foreach (var fileRef in item.References)
            {
                fileItem.AddReference(fileRef);
            }

            foreach (var pkg in item.PackageReferences)
            {
                fileItem.AddPackageReference(pkg.PackageType, pkg.Id, pkg.Version, pkg.FrameworkVersion, string.Empty);
            }

            foreach (var url in item.UrlReferences)
            {
                fileItem.AddUrlReference(url.Url, url.Path);
            }

            await writer.SaveFileAsync(fileItem, item.Repository.RepositoryId, true, forceDetails);
        }

        async Task IWriteFileDetails.DeleteAsync(DataModels.FileDetails item)
        {
            using var operation = GetWriter();
            var writer = operation.Service;
            var fileItem = new ProjectData.FileItem(fileLogger)
            {
                Id = item.Id,
                Url = item.Url,
                FileType = item.FileType,
                Path = item.Path,
                CommitId = item.CommitId
            };

            await writer.DeleteFileAsync(fileItem, item.Repository.RepositoryId);
        }

        #endregion

        #region Private Methods

        private static DataStorage.StorageOperation<IStorageWriter> GetWriter()
        {
            return DataStorage.StorageFactory.GetStorageWriter();
        }

        #endregion
    }
}
