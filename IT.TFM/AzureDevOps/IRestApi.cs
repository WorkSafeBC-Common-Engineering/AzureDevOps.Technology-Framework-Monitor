using AzureDevOps.Models;

using ProjectData;

namespace AzureDevOps
{
    public interface IRestApi
    {
        string Token { get; set; }

        string Organization { get; set; }

        string BaseUrl { get; set; }

        string Project { get; set; }

        string Repository { get; set; }

        int Pipeline { get; set; }

        int Run { get; set; }

        int Log { get; set; }

        int ReleaseDefinition { get; set; }

        string RepositoryBranch { get; set; }

        int PagingTop { get; set; }

        int PagingSkip { get; set; }

        void Initialize(string organizationUrl);

        Task<AzDoProject?> GetProjectAsync(string projectId);

        Task<AzDoProjectList> GetProjectsAsync();

        Task<AzDoReleaseList> ListReleasesAsync();

        Task<AzDoRepository?> GetRepositoryAsync(string repositoryId);

        Task<AzDoRepositoryList> GetRepositoriesAsync();

        Task<AzDoPipelineRunList> GetPipelineRunsAsync();

        Task<AzDoPipelineRunLogs> GetPipelineRunLogsAsync();

        Task<AzDoFileList> GetFilesAsync();

        Task<string> DownloadRepositoryAsync();

        Task<IEnumerable<AzDoPipeline>> GetPipelinesAsync();

        Task<string> GetPipelineRunLogSignedUrlAsync();

        Task<string> GetPipelineLogContentAsync(string url);

        Task<DeploymentSettings> GetClassicReleaseDeploymentSettingsAsync(string url);
    }
}
