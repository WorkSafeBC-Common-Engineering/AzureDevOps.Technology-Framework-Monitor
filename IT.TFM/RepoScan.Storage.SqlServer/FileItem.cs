using ProjectData.Interfaces;
using RepoScan.DataModels;
using DataStorage = Storage;
using System.Collections.Generic;
using System.Linq;
using ProjectData;
using System.Threading.Tasks;

namespace RepoScan.Storage.SqlServer
{
    public class FileItem : IReadFileItem, IWriteFileItem
    {
        private readonly Microsoft.Extensions.Logging.ILogger<ProjectData.FileItem> fileLogger;

        public FileItem(Microsoft.Extensions.Logging.ILogger<ProjectData.FileItem> fileLogger)
        {
            System.ArgumentNullException.ThrowIfNull(fileLogger);
            this.fileLogger = fileLogger;
        }

        #region IReadFileItem Implementation

        async Task<IEnumerable<DataModels.FileItem>> IReadFileItem.ReadAsync()
        {
            using var operation = GetReader();
            var reader = operation.Service;
            var fileItems = new List<DataModels.FileItem>();
            foreach (var item in await reader.GetFilesAsync())
            {
                var fileItem = new DataModels.FileItem
                {
                    Id = item.Id,
                    FileType = item.FileType,
                    Path = item.Path,
                    Url = item.Url
                };

                fileItems.Add(fileItem);
            }

            return fileItems;
        }

        async Task<IEnumerable<DataModels.FileItem>> IReadFileItem.ReadAsync(string repoId)
        {
            using var operation = GetReader();

            var repoFiles = await operation.Service.GetFilesAsync(repoId);

            return [.. repoFiles.Select(f => new DataModels.FileItem
            {
                Id = f.Id,
                FileType = f.FileType,
                Path = f.Path,
                Url = f.Url,
                CommitId = f.CommitId
            })];
        }

        async Task<IEnumerable<DataModels.FileItem>> IReadFileItem.ReadDetailsAsync()
        {
            using var operation = GetReader();
            var reader = operation.Service;
            var fileItems = new List<DataModels.FileItem>();
            foreach (var item in await reader.GetFilesAsync())
            {
                var repo = await reader.GetRepositoryAsync(item.RepositoryId);
                if (repo == null)
                {
                    continue;
                }

                var fileItem = new DataModels.FileItem
                {
                    Id = item.Id,
                    FileType = item.FileType,
                    Path = item.Path,
                    Url = item.Url,
                    Repository = new RepositoryItem
                    {
                        OrgName = repo.OrgName,
                        RepositoryId = repo.Id
                    }
                };

                fileItems.Add(fileItem);
            }

            return fileItems;
        }

        async Task<IEnumerable<DataModels.FileItem>> IReadFileItem.YamlReadAsync(string repoId)
        {
            using var operation = GetReader();

            var repoFiles = await operation.Service.GetYamlFilesAsync(repoId);

            return [.. repoFiles.Select(f => new DataModels.FileItem
            {
                Id = f.Id,
                FileType = f.FileType,
                Path = f.Path,
                Url = f.Url,
                CommitId = f.CommitId
            })];
        }

        async Task<IEnumerable<DataModels.FileItem>> IReadFileItem.ReadPropertiesForFileTypeAsync(FileItemType fileType, string property, string value)
        {
            using var operation = GetReader();
            var files = await operation.Service.GetFilesWithPropertiesAsync(fileType, property, value);

            var dataFiles = files.Select(f => new DataModels.FileItem
            {
                Id = f.Id,
                FileType = fileType,
                Path = f.Path,
                Url = f.Url,
                Repository = new RepositoryItem
                {
                    RepositoryId = f.RepositoryId
                },                
                CommitId = f.CommitId
            }).ToArray();

            return dataFiles;
        }

        #endregion

        #region IWriteFileItem Implementation

        async Task IWriteFileItem.WriteAsync(DataModels.FileItem item, bool saveDetails, bool forceDetails)
        {
            using var operation = GetWriter();
            var writer = operation.Service;

            var fileItem = new ProjectData.FileItem(fileLogger)
            {
                Id = item.Id,
                FileType = item.FileType,
                Path = item.Path,
                Url = item.Url,
                CommitId = item.CommitId
            };

            await writer.SaveFileAsync(fileItem, item.Repository.RepositoryId, saveDetails, forceDetails);
        }

        async Task IWriteFileItem.DeleteAsync(DataModels.FileItem item)
        {
            using var operation = GetWriter();
            var writer = operation.Service;

            var fileItem = new ProjectData.FileItem(fileLogger)
            {
                Id = item.Id,
            };

            await writer.DeleteFileAsync(fileItem, item.Repository.RepositoryId);
        }

        #endregion

        #region Private Methods

        private static DataStorage.StorageOperation<IStorageWriter> GetWriter()
        {
            return DataStorage.StorageFactory.GetStorageWriter();
        }

        private static DataStorage.StorageOperation<IStorageReader> GetReader()
        {
            return DataStorage.StorageFactory.GetStorageReader();
        }

        #endregion
    }
}
