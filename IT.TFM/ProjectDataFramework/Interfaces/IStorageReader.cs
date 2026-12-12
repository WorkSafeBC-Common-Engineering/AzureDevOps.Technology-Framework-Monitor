using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ProjectData.Interfaces
{
    public interface IStorageReader : IDisposable
    {
        void Initialize(string configuration);

        bool IsDatabase { get; }

        Task<Organization> GetOrganizationAsync(string projectId, string repositoryId);

        Repository GetRepository();

        Task<Repository> GetRepositoryAsync(Guid id);

        Task<IEnumerable<string>> GetRepositoryIdsAsync();

        Task<IEnumerable<FileItem>> GetFilesAsync();

        Task<IEnumerable<FileItem>> GetFilesAsync(string id);

        Task<IEnumerable<FileItem>> GetYamlFilesAsync(string id);

        Task<IEnumerable<Pipeline>> GetPipelinesAsync(string repositoryId);

        Task<IEnumerable<Pipeline>> GetPipelinesAsync(string repositoryId, string filePath);

        Task<IEnumerable<Pipeline>> GetPipelinesByTypeAsync(string pipelineType);

        Task<IEnumerable<Pipeline>> FindPipelinesAsync(string projectId, string repositoryId, string portfolio, string product);

        Task<IEnumerable<int>> GetPipelineIdsForProjectAsync(string projectId);

        Task<Pipeline[]> GetPipelinesByFileReferenceAsync(string repositoryId, string path);

        Task<Pipeline> GetPipelineAsync(string projectId, int pipelineId);

        Task<IEnumerable<NuGetFeed>> GetNuGetFeedsAsync();

        Task<IEnumerable<FileItem>> GetFilesWithPropertiesAsync(FileItemType fileType, string propertyId, string propertyValue);

        IEnumerable<EolVersion> GetEolVersions();

        Task<IEnumerable<EolVersion>> GetEolVersionsAsync();
    }
}
